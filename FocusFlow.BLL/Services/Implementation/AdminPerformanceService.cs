using System.Collections.Concurrent;

namespace FocusFlow.BLL.Services.Implementation;

public sealed class RequestMetricsCollector : IRequestMetricsCollector
{
    private const int MaxSamples = 5000;
    private readonly object _sync = new();
    private readonly Queue<RequestMetricSample> _samples = new();
    private readonly DateTime _startedAt = DateTime.UtcNow;

    public void Record(string method, string path, double elapsedMs, int statusCode)
    {
        var sample = new RequestMetricSample(
            string.IsNullOrWhiteSpace(method) ? "GET" : method.ToUpperInvariant(),
            string.IsNullOrWhiteSpace(path) ? "/" : path,
            Math.Max(0, elapsedMs),
            statusCode,
            DateTime.UtcNow);

        lock (_sync)
        {
            _samples.Enqueue(sample);
            while (_samples.Count > MaxSamples)
            {
                _samples.Dequeue();
            }
        }
    }

    public RequestMetricsSnapshot Snapshot()
    {
        RequestMetricSample[] copy;
        lock (_sync)
        {
            copy = _samples.ToArray();
        }

        long memory;
        int threads;
        try
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            memory = process.WorkingSet64;
            threads = process.Threads.Count;
        }
        catch
        {
            memory = 0;
            threads = 0;
        }

        return new RequestMetricsSnapshot(
            _startedAt,
            copy.Length,
            DateTime.UtcNow - _startedAt,
            copy,
            memory,
            threads);
    }
}

public class AdminPerformanceService : IAdminPerformanceService
{
    private readonly IRequestMetricsCollector _collector;
    private readonly IUnitOfWork _uow;

    public AdminPerformanceService(IRequestMetricsCollector collector, IUnitOfWork uow)
    {
        _collector = collector;
        _uow = uow;
    }

    public async Task<AdminPerformanceDto> GetPerformanceAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = _collector.Snapshot();
        var samples = snapshot.Recent;
        var durations = samples.Select(s => s.ElapsedMs).OrderBy(v => v).ToList();

        var p50 = Percentile(durations, 50);
        var p95 = Percentile(durations, 95);
        var p99 = Percentile(durations, 99);
        var total = snapshot.TotalRequests;
        var errors = samples.Count(s => s.StatusCode >= 400);
        var errorRate = durations.Count == 0 ? 0 : Math.Round(errors * 100.0 / durations.Count, 2);
        var uptimeMinutes = Math.Max(1, snapshot.Uptime.TotalMinutes);
        var rpm = Math.Round(total / uptimeMinutes, 2);

        var endpoints = samples
            .GroupBy(s => new { s.Method, s.Path })
            .Select(g =>
            {
                var ordered = g.Select(s => s.ElapsedMs).OrderBy(v => v).ToList();
                var errorCount = g.Count(s => s.StatusCode >= 400);
                return new AdminEndpointMetricDto(
                    g.Key.Path,
                    g.Key.Method,
                    g.Count(),
                    Math.Round(ordered.Average(), 1),
                    Percentile(ordered, 95),
                    Math.Round(errorCount * 100.0 / g.Count(), 2));
            })
            .ToList();

        var slowest = endpoints.OrderByDescending(e => e.AverageMs).Take(8).ToList();
        var mostCalled = endpoints.OrderByDescending(e => e.Requests).Take(8).ToList();

        var trendStart = DateTime.UtcNow.AddMinutes(-29);
        var buckets = samples
            .Where(s => s.AtUtc >= trendStart)
            .GroupBy(s => new DateTime(s.AtUtc.Year, s.AtUtc.Month, s.AtUtc.Day, s.AtUtc.Hour, s.AtUtc.Minute, 0, DateTimeKind.Utc))
            .ToDictionary(g => g.Key, g => (double)g.Count());

        var requestsTrend = new List<AdminChartPointDto>();
        for (var minute = new DateTime(trendStart.Year, trendStart.Month, trendStart.Day, trendStart.Hour, trendStart.Minute, 0, DateTimeKind.Utc);
             minute <= DateTime.UtcNow;
             minute = minute.AddMinutes(1))
        {
            requestsTrend.Add(new AdminChartPointDto(minute.ToString("HH:mm"), buckets.GetValueOrDefault(minute, 0)));
        }

        bool healthy;
        string healthStatus;
        try
        {
            await _uow.Users.CountAsync(u => true, cancellationToken);
            healthy = true;
            healthStatus = "Database reachable · application responding";
        }
        catch (System.Exception ex)
        {
            healthy = false;
            healthStatus = "Health check failed: " + ex.GetType().Name;
        }

        var databaseMetrics = new List<AdminMetricAvailabilityDto>
        {
            new("Database availability", healthy ? "Available" : "Unavailable", healthStatus),
            new("Query execution time", "Unavailable", "Requires OpenTelemetry SQL instrumentation or SQL Server DMV sampling."),
            new("Slow queries", "Unavailable", "Requires query-store/DMV sampling; not enabled in this environment."),
            new("Failed connections", "Unavailable", "Requires SQL Server counter export (Prometheus/Grafana)."),
            new("Connection pool metrics", "Unavailable", "Requires OpenTelemetry connection-pool instrumentation."),
            new("Transaction failures", "Unavailable", "Requires SQL Server error counter export.")
        };

        var infrastructureMetrics = new List<AdminMetricAvailabilityDto>
        {
            new("Application uptime", "Available", $"Instrumented since {snapshot.StartedAt:u}."),
            new("Process memory", "Available", $"{snapshot.ProcessMemoryBytes / (1024.0 * 1024.0):0.0} MB working set."),
            new("CPU usage", "Unavailable", "Requires host metrics exporter (Prometheus node exporter / OpenTelemetry)."),
            new("Disk usage", "Unavailable", "Requires host metrics exporter."),
            new("Network traffic", "Unavailable", "Requires host metrics exporter."),
            new("Health check status", healthy ? "Available" : "Unavailable", healthStatus)
        };

        return new AdminPerformanceDto(
            snapshot.StartedAt,
            Math.Round(snapshot.Uptime.TotalHours, 2),
            total,
            rpm,
            p50,
            p95,
            p99,
            errorRate,
            slowest,
            mostCalled,
            requestsTrend,
            healthy,
            healthStatus,
            snapshot.ProcessMemoryBytes,
            snapshot.ThreadCount,
            databaseMetrics,
            infrastructureMetrics);
    }

    private static double Percentile(IReadOnlyList<double> ordered, int percentile)
    {
        if (ordered.Count == 0)
        {
            return 0;
        }

        var rank = (percentile / 100.0) * (ordered.Count - 1);
        var low = (int)Math.Floor(rank);
        var high = (int)Math.Ceiling(rank);
        var value = ordered[low] + (ordered[high] - ordered[low]) * (rank - low);
        return Math.Round(value, 1);
    }
}
