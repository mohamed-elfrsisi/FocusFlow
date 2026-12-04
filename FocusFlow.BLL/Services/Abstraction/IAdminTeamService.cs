namespace FocusFlow.BLL.Services.Abstraction;

public interface IAdminTeamService
{
    Task<AdminTeamListDto> GetTeamsAsync(string? search, string? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> GetTeamAsync(int teamId, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> LockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> UnlockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> TransferOwnershipAsync(string adminUserId, int teamId, AdminTransferOwnershipRequest request, CancellationToken cancellationToken = default);
    Task DeleteTeamAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default);
}
