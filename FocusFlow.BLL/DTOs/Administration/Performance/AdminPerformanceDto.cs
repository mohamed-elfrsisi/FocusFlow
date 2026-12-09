namespace FocusFlow.BLL.DTOs.Administration.Performance;

public record AdminPerformanceDto(
    DateTime StartedAt,
    double UptimeHours,
    int TotalRequests,
    double RequestsPerMinute,
    double P50Ms,
    double P95Ms,
    double P99Ms,
    double ErrorRate,
    IReadOnlyList<AdminEndpointMetricDto> SlowestEndpoints,
    IReadOnlyList<AdminEndpointMetricDto> MostCalledEndpoints,
    IReadOnlyList<AdminChartPointDto> RequestsTrend,
    bool HealthHealthy,
    string HealthStatus,
    long ProcessMemoryBytes,
    int ThreadCount,
    IReadOnlyList<AdminMetricAvailabilityDto> DatabaseMetrics,
    IReadOnlyList<AdminMetricAvailabilityDto> InfrastructureMetrics,
    double DbLatencyMs = 0,
    IReadOnlyList<AdminPerformanceCheckDto>? RecentChecks = null);
