namespace FocusFlow.BLL.Services.Abstraction;

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(string userId, CancellationToken cancellationToken = default);
}
