namespace FocusFlow.BLL.Services.Abstractions.Planning;

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(string userId, CancellationToken cancellationToken = default);
}
