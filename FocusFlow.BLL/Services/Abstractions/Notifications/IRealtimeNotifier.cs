namespace FocusFlow.BLL.Services.Abstractions.Notifications;

public interface IRealtimeNotifier
{
    Task NotifySessionStartedAsync(int teamId, SessionStartedEventDto payload, CancellationToken cancellationToken = default);
    Task NotifySessionClosedAsync(int teamId, int sessionId, IReadOnlyList<SessionResultDto> results, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default);
    Task NotifyNotificationAsync(string userId, NotificationDto notification, CancellationToken cancellationToken = default);
    Task NotifyMemberJoinedAsync(int teamId, TeamMemberDto member, CancellationToken cancellationToken = default);
    Task NotifyMemberLeftAsync(int teamId, string userId, CancellationToken cancellationToken = default);
    Task NotifyJoinRequestAsync(string ownerId, TeamInvitationDto request, CancellationToken cancellationToken = default);
    Task NotifyLeaderboardAsync(int teamId, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default);
    Task NotifyTeamMessageAsync(int teamId, int? sessionId, MessageDto message, CancellationToken cancellationToken = default);
    Task NotifyParticipantJoinedAsync(int sessionId, SessionParticipantDto participant, CancellationToken cancellationToken = default);
    Task NotifyParticipantLeftAsync(int sessionId, string userId, CancellationToken cancellationToken = default);
    Task NotifyBoxChangedAsync(int sessionId, string userId, IReadOnlyList<SessionTaskDto> box, CancellationToken cancellationToken = default);
    Task NotifySharedBoxChangedAsync(int sessionId, IReadOnlyList<TeamTaskDto> tasks, CancellationToken cancellationToken = default);
    Task NotifyTeamTasksChangedAsync(int teamId, IReadOnlyList<TeamTaskDto> tasks, CancellationToken cancellationToken = default);
    Task NotifyTimerStateAsync(int sessionId, TimerStateDto state, CancellationToken cancellationToken = default);
    Task NotifyPhaseChangedAsync(int sessionId, PhaseChangedDto payload, CancellationToken cancellationToken = default);
    Task NotifyHostChangedAsync(int sessionId, string userId, CancellationToken cancellationToken = default);
}
