namespace FocusFlow.BLL.Services.Abstraction;

public interface IAdminDashboardService
{
    Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<AdminAuditLogListDto> GetAuditLogsAsync(string? search, string? action, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminAuditLogDto>> GetRecentAuditAsync(int take, CancellationToken cancellationToken = default);
}
