namespace FocusFlow.BLL.Services.Abstractions.Administration;

public interface IAdminTeamService
{
    Task<AdminTeamListDto> GetTeamsAsync(string? search, string? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> GetTeamAsync(int teamId, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> LockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> UnlockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> TransferOwnershipAsync(string adminUserId, int teamId, AdminTransferOwnershipRequest request, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> CreateTeamAsync(string adminUserId, AdminCreateTeamRequest request, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> UpdateTeamAsync(string adminUserId, int teamId, AdminUpdateTeamRequest request, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> AddMemberAsync(string adminUserId, int teamId, AdminTeamMemberRequest request, CancellationToken cancellationToken = default);
    Task<AdminTeamDetailDto> RemoveMemberAsync(string adminUserId, int teamId, string targetUserId, string reason, CancellationToken cancellationToken = default);
    Task DeleteTeamAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default);
}
