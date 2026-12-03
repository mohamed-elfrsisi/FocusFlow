namespace FocusFlow.BLL.Services.Abstraction;

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(int userId, CancellationToken cancellationToken = default);
}
