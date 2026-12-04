namespace FocusFlow.BLL.Services.Abstraction;

public interface IAdminUserService
{
    Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(string? search, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminAuditLogDto>> GetAuditLogsAsync(CancellationToken cancellationToken = default);
    Task<AdminUserDto> PromoteAsync(string adminUserId, string targetUserId, CancellationToken cancellationToken = default);
    Task<AdminUserDto> DemoteAsync(string adminUserId, string targetUserId, CancellationToken cancellationToken = default);
}
