namespace FocusFlow.DAL.Repositories.Abstractions.Teams;

public interface ITeamRepository : IGenericRepository<Team>
{
    Task<List<TeamMember>> GetMembershipsForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<Team?> GetWithOwnerAsync(int teamId, CancellationToken cancellationToken = default);
    Task<Team?> GetWithMembersAsync(int teamId, CancellationToken cancellationToken = default);
    Task<List<TeamMember>> GetMembersAsync(int teamId, CancellationToken cancellationToken = default);
    Task<TeamMember?> GetMembershipAsync(int teamId, string userId, CancellationToken cancellationToken = default);
    Task<List<Team>> SearchAsync(string name, CancellationToken cancellationToken = default);
    Task<bool> IsNameTakenAsync(string name, CancellationToken cancellationToken = default);
    Task<Team?> GetByJoinTokenAsync(string joinToken, CancellationToken cancellationToken = default);
    Task<List<TeamInvitation>> GetPendingInvitationsAsync(int teamId, CancellationToken cancellationToken = default);
    Task<TeamInvitation?> GetInvitationAsync(int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task<TeamInvitation?> GetPendingInvitationAsync(int teamId, string userId, CancellationToken cancellationToken = default);
    Task<List<TeamMessage>> GetMessagesAsync(int teamId, int? beforeId, int limit, CancellationToken cancellationToken = default);
    Task<TeamMessage?> GetMessageAsync(int messageId, CancellationToken cancellationToken = default);
    Task<List<TeamTask>> GetTasksAsync(int teamId, CancellationToken cancellationToken = default);
    Task<TeamTask?> GetTaskAsync(int teamId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<int> CountMembersAsync(int teamId, CancellationToken cancellationToken = default);
    Task<List<TeamMember>> GetLeaderboardAsync(int teamId, CancellationToken cancellationToken = default);
    Task<List<TeamMember>> GetEarliestMembersAsync(int teamId, string? excludeUserId, CancellationToken cancellationToken = default);
    Task<List<TeamMember>> GetMembershipsWithTeamsAsync(string userId, CancellationToken cancellationToken = default);
}
