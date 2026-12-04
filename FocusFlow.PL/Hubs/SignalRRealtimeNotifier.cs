namespace FocusFlow.PL.Hubs;

public class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<TeamHub> _teamHub;
    private readonly IHubContext<SessionHub> _sessionHub;

    public SignalRRealtimeNotifier(IHubContext<TeamHub> teamHub, IHubContext<SessionHub> sessionHub)
    {
        _teamHub = teamHub;
        _sessionHub = sessionHub;
    }

    public Task NotifySessionStartedAsync(int teamId, SessionStartedEventDto payload, CancellationToken cancellationToken = default)
        => _teamHub.Clients.Group(TeamGroups.Team(teamId)).SendAsync("SessionStarted", payload, cancellationToken);

    public async Task NotifySessionClosedAsync(int teamId, int sessionId, IReadOnlyList<SessionResultDto> results,
        IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default)
    {
        await _teamHub.Clients.Group(TeamGroups.Team(teamId))
            .SendAsync("SessionClosed", new { teamId, sessionId, results, leaderboard }, cancellationToken);
        await _sessionHub.Clients.Group(SessionGroups.Session(sessionId))
            .SendAsync("SessionClosed", new { results }, cancellationToken);
    }

    public Task NotifyNotificationAsync(string userId, NotificationDto notification, CancellationToken cancellationToken = default)
        => _teamHub.Clients.Group(TeamGroups.User(userId)).SendAsync("NotificationReceived", notification, cancellationToken);

    public Task NotifyMemberJoinedAsync(int teamId, TeamMemberDto member, CancellationToken cancellationToken = default)
        => _teamHub.Clients.Group(TeamGroups.Team(teamId)).SendAsync("MemberJoined", member, cancellationToken);

    public Task NotifyMemberLeftAsync(int teamId, string userId, CancellationToken cancellationToken = default)
        => _teamHub.Clients.Group(TeamGroups.Team(teamId)).SendAsync("MemberLeft", userId, cancellationToken);

    public Task NotifyJoinRequestAsync(string ownerId, TeamInvitationDto request, CancellationToken cancellationToken = default)
        => _teamHub.Clients.Group(TeamGroups.User(ownerId)).SendAsync("JoinRequestReceived", request, cancellationToken);

    public Task NotifyLeaderboardAsync(int teamId, IReadOnlyList<LeaderboardEntryDto> leaderboard, CancellationToken cancellationToken = default)
        => _teamHub.Clients.Group(TeamGroups.Team(teamId)).SendAsync("LeaderboardUpdated", leaderboard, cancellationToken);

    public async Task NotifyTeamMessageAsync(int teamId, int? sessionId, MessageDto message, CancellationToken cancellationToken = default)
    {
        await _teamHub.Clients.Group(TeamGroups.Team(teamId)).SendAsync("MessageReceived", message, cancellationToken);
        if (sessionId.HasValue)
        {
            await _sessionHub.Clients.Group(SessionGroups.Session(sessionId.Value)).SendAsync("MessageReceived", message, cancellationToken);
        }
    }

    public Task NotifyParticipantJoinedAsync(int sessionId, SessionParticipantDto participant, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("ParticipantJoined", participant, cancellationToken);

    public Task NotifyParticipantLeftAsync(int sessionId, string userId, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("ParticipantLeft", userId, cancellationToken);

    public Task NotifyBoxChangedAsync(int sessionId, string userId, IReadOnlyList<SessionTaskDto> box, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("BoxChanged", new { userId, box }, cancellationToken);

    public Task NotifySharedBoxChangedAsync(int sessionId, IReadOnlyList<TeamTaskDto> tasks, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("SharedBoxChanged", tasks, cancellationToken);

    public Task NotifyTimerStateAsync(int sessionId, TimerStateDto state, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("TimerState", state, cancellationToken);

    public Task NotifyPhaseChangedAsync(int sessionId, PhaseChangedDto payload, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("PhaseChanged", payload, cancellationToken);

    public Task NotifyHostChangedAsync(int sessionId, string userId, CancellationToken cancellationToken = default)
        => _sessionHub.Clients.Group(SessionGroups.Session(sessionId)).SendAsync("HostChanged", userId, cancellationToken);
}

public static class TeamGroups
{
    public static string Team(int teamId) => $"team-{teamId}";
    public static string User(string userId) => $"user-{userId}";
}

public static class SessionGroups
{
    public static string Session(int sessionId) => $"session-{sessionId}";
}
