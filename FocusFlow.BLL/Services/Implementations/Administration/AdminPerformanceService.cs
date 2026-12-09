using System.Collections.Concurrent;

namespace FocusFlow.BLL.Services.Implementations.Administration;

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
        double dbLatencyMs = 0;
        var dbSw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await _uow.Users.CountAsync(u => true, cancellationToken);
            dbSw.Stop();
            dbLatencyMs = Math.Round(dbSw.Elapsed.TotalMilliseconds, 1);
            healthy = true;
            healthStatus = $"Database reachable ({dbLatencyMs} ms) · application responding";
        }
        catch (System.Exception ex)
        {
            dbSw.Stop();
            healthy = false;
            healthStatus = "Health check failed: " + ex.GetType().Name;
        }

        var databaseMetrics = new List<AdminMetricAvailabilityDto>
        {
            new("Database availability", healthy ? "Available" : "Unavailable", healthStatus),
            new("Query execution time", healthy ? "Available" : "Unavailable", healthy ? $"Live probe latency: {dbLatencyMs} ms." : "Probe failed."),
            new("Slow queries", "Unavailable", "Requires query-store/DMV sampling; not enabled in this environment."),
            new("Failed connections", "Unavailable", "Requires SQL Server counter export (Prometheus/Grafana)."),
            new("Connection pool metrics", "Unavailable", "Requires OpenTelemetry connection-pool instrumentation."),
            new("Transaction failures", "Unavailable", "Requires SQL Server error counter export.")
        };

        var cpuPct = 0.0;
        string cpuDetail = "Measured from process CPU time.";
        try
        {
            using var proc = System.Diagnostics.Process.GetCurrentProcess();
            var totalMs = Math.Max(1.0, snapshot.Uptime.TotalMilliseconds * Environment.ProcessorCount);
            cpuPct = Math.Round(Math.Clamp(proc.TotalProcessorTime.TotalMilliseconds * 100.0 / totalMs, 0.0, 100.0), 2);
            cpuDetail = $"{cpuPct:0.00}% average across {Environment.ProcessorCount} vCPU(s).";
        }
        catch
        {
            cpuDetail = "Process CPU counter unavailable.";
        }

        var diskStatus = "Unavailable";
        var diskDetail = "Drive info unavailable.";
        try
        {
            var root = Path.GetPathRoot(AppContext.BaseDirectory) ?? "/";
            var drive = new DriveInfo(root);
            if (drive.IsReady && drive.TotalSize > 0)
            {
                var usedGb = (drive.TotalSize - drive.AvailableFreeSpace) / (1024.0 * 1024.0 * 1024.0);
                var totalGb = drive.TotalSize / (1024.0 * 1024.0 * 1024.0);
                var usedPct = Math.Round(usedGb * 100.0 / totalGb, 1);
                diskStatus = "Available";
                diskDetail = $"{usedGb:0.1} / {totalGb:0.1} GB used ({usedPct}%).";
            }
        }
        catch
        {
            diskStatus = "Unavailable";
        }

        var infrastructureMetrics = new List<AdminMetricAvailabilityDto>
        {
            new("Application uptime", "Available", $"Instrumented since {snapshot.StartedAt:u}."),
            new("Process memory", "Available", $"{snapshot.ProcessMemoryBytes / (1024.0 * 1024.0):0.0} MB working set."),
            new("CPU usage", "Available", cpuDetail),
            new("Disk usage", diskStatus, diskDetail),
            new("Network traffic", "Unavailable", "Requires host metrics exporter (Prometheus node exporter)."),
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
            infrastructureMetrics,
            dbLatencyMs,
            _collector.GetRecentChecks());
    }

    public async Task<AdminPerformanceCheckDto> RunCheckAsync(string mode, CancellationToken cancellationToken = default)
    {
        var normalized = string.Equals(mode?.Trim(), "mobile", StringComparison.OrdinalIgnoreCase)
            ? "Mobile"
            : string.Equals(mode?.Trim(), "api", StringComparison.OrdinalIgnoreCase)
                ? "API"
                : "Desktop";

        var perf = await GetPerformanceAsync(cancellationToken);
        var penalty = Math.Min(35.0, perf.P50Ms / 25.0)
            + Math.Min(30.0, perf.DbLatencyMs / 12.0)
            + Math.Min(35.0, perf.ErrorRate * 3.0);
        if (!perf.HealthHealthy) penalty = 90;
        var score = (int)Math.Clamp(Math.Round(100.0 - penalty), 0, 100);
        var memMb = perf.ProcessMemoryBytes / (1024 * 1024);

        var result = new AdminPerformanceCheckDto(
            DateTime.UtcNow,
            normalized,
            score,
            perf.DbLatencyMs,
            perf.P95Ms,
            perf.ErrorRate,
            memMb);

        _collector.RecordCheck(result);
        return result;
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
