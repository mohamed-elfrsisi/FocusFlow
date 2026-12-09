using System.Collections.Concurrent;

namespace FocusFlow.BLL.Services.Implementations.Administration;

public sealed class RequestMetricsCollector : IRequestMetricsCollector
{
    private const int MaxSamples = 5000;
    private const int MaxChecks = 10;
    private readonly object _sync = new();
    private readonly Queue<RequestMetricSample> _samples = new();
    private readonly List<AdminPerformanceCheckDto> _checks = new();
    private readonly DateTime _startedAt = DateTime.UtcNow;

    public void RecordCheck(AdminPerformanceCheckDto check)
    {
        lock (_sync)
        {
            _checks.Insert(0, check);
            if (_checks.Count > MaxChecks)
            {
                _checks.RemoveRange(MaxChecks, _checks.Count - MaxChecks);
            }
        }
    }

    public IReadOnlyList<AdminPerformanceCheckDto> GetRecentChecks()
    {
        lock (_sync)
        {
            return _checks.ToList();
        }
    }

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
