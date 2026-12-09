namespace FocusFlow.BLL.Services.Abstractions.Administration;

public record RequestMetricsSnapshot(
    DateTime StartedAt,
    int TotalRequests,
    TimeSpan Uptime,
    IReadOnlyList<RequestMetricSample> Recent,
    long ProcessMemoryBytes,
    int ThreadCount);
