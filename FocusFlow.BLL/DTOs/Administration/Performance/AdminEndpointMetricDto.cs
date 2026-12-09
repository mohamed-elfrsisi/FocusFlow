namespace FocusFlow.BLL.DTOs.Administration.Performance;

// ---------------------------------------------------------------------------
// Performance monitoring
// ---------------------------------------------------------------------------

public record AdminEndpointMetricDto(
    string Endpoint,
    string Method,
    int Requests,
    double AverageMs,
    double P95Ms,
    double ErrorRate);
