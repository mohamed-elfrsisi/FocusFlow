namespace FocusFlow.BLL.Services.Abstractions.Teams;

public interface ITeamService
{
    Task<IReadOnlyList<TeamSummaryDto>> GetTeamsAsync(string userId, CancellationToken cancellationToken = default);
    Task<TeamRoomDto> CreateTeamAsync(string userId, CreateTeamRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamSearchResultDto>> SearchTeamsAsync(string name, CancellationToken cancellationToken = default);
    Task<MessageResponse> RequestJoinAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task<InvitePreviewDto> PreviewInviteAsync(string joinToken, CancellationToken cancellationToken = default);
    Task<JoinResultDto> JoinByInviteAsync(string userId, string joinToken, CancellationToken cancellationToken = default);
    Task<TeamRoomDto> GetTeamRoomAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task SetAccessAsync(string userId, int teamId, AccessModeRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamInvitationDto>> GetPendingRequestsAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamMemberDto> AcceptRequestAsync(string userId, int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task RejectRequestAsync(string userId, int teamId, int invitationId, CancellationToken cancellationToken = default);
    Task<MessageResponse> LeaveTeamAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(string userId, int teamId, int? before, int limit, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(string userId, int teamId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamTaskDto>> GetTeamTasksAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> CreateTeamTaskAsync(string userId, int teamId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> UpdateTeamTaskAsync(string userId, int teamId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> AssignTaskAsync(string userId, int teamId, AssignTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> RespondToAssignedTaskAsync(string userId, int teamId, int teamTaskId, RespondTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> SetMyTaskPriorityAsync(string userId, int teamId, int teamTaskId, SetTeamTaskPriorityRequest request, CancellationToken cancellationToken = default);
    Task DeleteTeamTaskAsync(string userId, int teamId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(string userId, int teamId, CancellationToken cancellationToken = default);
}
