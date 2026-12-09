namespace FocusFlow.BLL.Services.Abstractions.Administration;

public interface IAdminUserService
{
    Task<AdminUserListDto> GetUsersAsync(
        string? search,
        string? role,
        string? status,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<AdminUserDetailDto> GetUserAsync(string targetUserId, CancellationToken cancellationToken = default);

    Task<AdminUserDto> CreateUserAsync(string adminUserId, AdminCreateUserRequest request, CancellationToken cancellationToken = default);

    Task<AdminUserDto> UpdateUserAsync(string adminUserId, string targetUserId, AdminUpdateUserRequest request, CancellationToken cancellationToken = default);

    Task<AdminUserDto> SetRoleAsync(string adminUserId, string targetUserId, AdminRoleRequest request, CancellationToken cancellationToken = default);

    Task<AdminUserDto> SuspendAsync(string adminUserId, string targetUserId, AdminSuspendRequest request, CancellationToken cancellationToken = default);

    Task<AdminUserDto> BanAsync(string adminUserId, string targetUserId, AdminBanRequest request, CancellationToken cancellationToken = default);

    Task<AdminUserDto> RestoreAsync(string adminUserId, string targetUserId, string reason, CancellationToken cancellationToken = default);

    Task DeleteUserAsync(string adminUserId, string targetUserId, string reason, CancellationToken cancellationToken = default);

    Task<AdminUserDto> PromoteAsync(string adminUserId, string targetUserId, CancellationToken cancellationToken = default);
    Task<AdminUserDto> DemoteAsync(string adminUserId, string targetUserId, CancellationToken cancellationToken = default);
}
