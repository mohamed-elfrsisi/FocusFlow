namespace FocusFlow.BLL.Services.Abstractions.Administration;

public interface IRequestMetricsCollector
{
    void Record(string method, string path, double elapsedMs, int statusCode);
    void RecordCheck(AdminPerformanceCheckDto check);
    IReadOnlyList<AdminPerformanceCheckDto> GetRecentChecks();
    RequestMetricsSnapshot Snapshot();
}
