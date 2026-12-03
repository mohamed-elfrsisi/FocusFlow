namespace FocusFlow.BLL.Services.Abstraction;

public interface IRealtimeNotifier
{
    Task NotifySessionStartedAsync(int teamId, SessionStartedEventDto payload, CancellationToken cancellationToken = default);
    Task NotifySessionClosedAsync(int teamId, int sessionId, IReadOnlyList<SessionResultDto> results, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default);
    Task NotifyNotificationAsync(int userId, NotificationDto notification, CancellationToken cancellationToken = default);
    Task NotifyMemberJoinedAsync(int teamId, TeamMemberDto member, CancellationToken cancellationToken = default);
    Task NotifyMemberLeftAsync(int teamId, int userId, CancellationToken cancellationToken = default);
    Task NotifyJoinRequestAsync(int ownerId, TeamInvitationDto request, CancellationToken cancellationToken = default);
    Task NotifyLeaderboardAsync(int teamId, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default);
    Task NotifyTeamMessageAsync(int teamId, int? sessionId, MessageDto message, CancellationToken cancellationToken = default);
    Task NotifyParticipantJoinedAsync(int sessionId, SessionParticipantDto participant, CancellationToken cancellationToken = default);
    Task NotifyParticipantLeftAsync(int sessionId, int userId, CancellationToken cancellationToken = default);
    Task NotifyBoxChangedAsync(int sessionId, int userId, IReadOnlyList<SessionTaskDto> box, CancellationToken cancellationToken = default);
    Task NotifySharedBoxChangedAsync(int sessionId, IReadOnlyList<TeamTaskDto> tasks, CancellationToken cancellationToken = default);
    Task NotifyTimerStateAsync(int sessionId, TimerStateDto state, CancellationToken cancellationToken = default);
    Task NotifyPhaseChangedAsync(int sessionId, PhaseChangedDto payload, CancellationToken cancellationToken = default);
    Task NotifyHostChangedAsync(int sessionId, int userId, CancellationToken cancellationToken = default);
}
