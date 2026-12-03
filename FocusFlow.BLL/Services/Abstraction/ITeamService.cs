namespace FocusFlow.BLL.Services.Abstraction;

public interface ITeamService
{
    Task<IReadOnlyList<TeamSummaryDto>> GetTeamsAsync(int userId, CancellationToken cancellationToken = default);
    Task<TeamRoomDto> CreateTeamAsync(int userId, CreateTeamRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamSearchResultDto>> SearchTeamsAsync(string name, CancellationToken cancellationToken = default);
    Task<MessageResponse> RequestJoinAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<InvitePreviewDto> PreviewInviteAsync(string joinToken, CancellationToken cancellationToken = default);
    Task<JoinResultDto> JoinByInviteAsync(int userId, string joinToken, CancellationToken cancellationToken = default);
    Task<TeamRoomDto> GetTeamRoomAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task SetAccessAsync(int userId, int teamId, AccessModeRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamInvitationDto>> GetPendingRequestsAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamMemberDto> AcceptRequestAsync(int userId, int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task RejectRequestAsync(int userId, int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task<MessageResponse> LeaveTeamAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(int userId, int teamId, int? before, int limit, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(int userId, int teamId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamTaskDto>> GetTeamTasksAsync(int userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> CreateTeamTaskAsync(int userId, int teamId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> UpdateTeamTaskAsync(int userId, int teamId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task DeleteTeamTaskAsync(int userId, int teamId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(int userId, int teamId, CancellationToken cancellationToken = default);
}
