namespace FocusFlow.BLL.Services.Abstractions.Administration;

public interface IAdminPerformanceService
{
    Task<AdminPerformanceDto> GetPerformanceAsync(CancellationToken cancellationToken = default);
    Task<AdminPerformanceCheckDto> RunCheckAsync(string mode, CancellationToken cancellationToken = default);
}
