namespace FocusFlow.BLL.Services.Abstractions.Administration;

public record RequestMetricSample(string Method, string Path, double ElapsedMs, int StatusCode, DateTime AtUtc);
