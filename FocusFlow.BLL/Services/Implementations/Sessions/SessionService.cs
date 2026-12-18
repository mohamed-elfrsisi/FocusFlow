using System.Collections.Concurrent;

namespace FocusFlow.BLL.Services.Implementations.Sessions;

public class SessionService : ISessionService
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> SessionLocks = new();

    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly INotificationService _notifications;
    private readonly ITeamService _teams;
    private readonly IRealtimeNotifier _notifier;
    private readonly AppOptions _options;
    private readonly ILogger<SessionService> Logger;

    public SessionService(
        IUnitOfWork uow,
        IClock clock,
        INotificationService notifications,
        ITeamService teams,
        IRealtimeNotifier notifier,
        IOptions<AppOptions> options,
        ILogger<SessionService> logger)
    {
        _uow = uow;
        _clock = clock;
        _notifications = notifications;
        _teams = teams;
        _notifier = notifier;
        _options = options.Value;
        Logger = logger;
    }

    /// <summary>
    /// Creates a focus session, starts its timer, and tells team members about it.
    /// </summary>
    public async Task<SessionDto> CreateSessionAsync(string userId, CreateSessionRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var mode = InputValidator.TimerMode(request.TimerMode);
            var defaults = _options.DefaultPomodoro;
            var focus = InputValidator.Minutes(request.FocusMinutes, defaults.FocusMinutes, "focusMinutes");
            var breakMinutes = InputValidator.Minutes(request.BreakMinutes, defaults.BreakMinutes, "breakMinutes");
            var longBreak = InputValidator.Minutes(request.LongBreakMinutes, defaults.LongBreakMinutes, "longBreakMinutes");
            var now = _clock.UtcNow;
            var starter = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            Team? team = null;
            if (request.TeamId.HasValue)
            {
                team = await _uow.Teams.GetWithOwnerAsync(request.TeamId.Value, cancellationToken)
                    ?? throw new NotFoundException("Team not found.");
                if (await _uow.Teams.GetMembershipAsync(team.TeamId, userId, cancellationToken) is null)
                {
                    throw new ForbiddenException("Only team members can start a team session.");
                }

                if (await _uow.Sessions.GetActiveForTeamAsync(team.TeamId, cancellationToken) is not null)
                {
                    throw new ConflictException("This team already has an active session.", "team_session_active");
                }
            }
            else if (await _uow.Sessions.HasActiveSoloAsync(userId, cancellationToken))
            {
                throw new ConflictException("You already have an active focus session.", "solo_session_active");
            }

            var session = new FocusSession
            {
                StartedBy = userId,
                TeamId = team?.TeamId,
                TimerMode = mode,
                FocusMinutes = focus,
                BreakMinutes = breakMinutes,
                LongBreakMinutes = longBreak,
                Status = SessionStatus.Active,
                CurrentPhase = SessionPhase.Focus,
                PhaseStartedAt = now,
                CompletedFocusCycles = 0,
                IsPaused = false,
                PausedElapsedSeconds = 0,
                HostUserId = team?.OwnerId ?? userId,
                StartedAt = now
            };

            await _uow.ExecuteInTransactionAsync(async ct =>
            {
                await _uow.Sessions.AddAsync(session, ct);
                await _uow.SaveChangesAsync(ct);

                var participant = new SessionParticipant
                {
                    SessionId = session.SessionId,
                    UserId = userId,
                    User = starter,
                    JoinedAt = now,
                    TasksCompleted = 0
                };
                await _uow.Participants.AddAsync(participant, ct);
                await _uow.SaveChangesAsync(ct);
                await AttachTasksAsync(participant, userId, request.TaskIds, ct);
                await _uow.SaveChangesAsync(ct);
            }, cancellationToken);

            if (team is not null)
            {
                var members = await _uow.Teams.GetMembersAsync(team.TeamId, cancellationToken);
                try
                {
                    await _notifications.NotifySessionStartedAsync(
                        team.TeamId,
                        team.TeamName,
                        session.SessionId,
                        userId,
                        starter.FullName,
                        members.Select(m => m.UserId).ToList(),
                        cancellationToken);
                }
                catch (System.Exception ex)
                {
                    Logger.LogWarning(ex, "Could not create session-start notifications for session {SessionId}.", session.SessionId);
                }

                await SafeNotifyAsync(() => _notifier.NotifySessionStartedAsync(team.TeamId,
                    new SessionStartedEventDto(team.TeamId, team.TeamName, session.SessionId, starter.FullName), cancellationToken), "session started");
            }

            return await GetSessionAsync(userId, session.SessionId, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Gets one focus session that the user is allowed to see.
    /// </summary>
    public Task<SessionDto> GetSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            return GetSessionCoreAsync(userId, sessionId, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Gets a session when a realtime connection wants to join its room.
    /// </summary>
    public Task<SessionDto> GetRoomForConnectionAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            return GetSessionCoreAsync(userId, sessionId, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Adds the user to an active focus session.
    /// </summary>
    public async Task<SessionDto> JoinSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            if (session.Status != SessionStatus.Active)
            {
                throw new ConflictException("This session has ended.", "session_closed");
            }

            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId);
            var now = _clock.UtcNow;
            var isNew = participant is null;
            if (participant is null)
            {
                var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                    ?? throw new NotFoundException("User not found.");
                participant = new SessionParticipant
                {
                    SessionId = session.SessionId,
                    UserId = userId,
                    User = user,
                    JoinedAt = now,
                    TasksCompleted = 0
                };
                session.Participants.Add(participant);
                await _uow.Participants.AddAsync(participant, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
            }
            else if (participant.LeftAt is not null)
            {
                participant.LeftAt = null;
            }

            await AttachTasksAsync(participant, userId, null, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            if (isNew)
            {
                var dto = BuildParticipantDto(participant, userId, session.HostUserId);
                await SafeNotifyAsync(() => _notifier.NotifyParticipantJoinedAsync(sessionId, dto, cancellationToken), "participant joined");
            }

            return await GetSessionCoreAsync(userId, sessionId, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Removes the user from a focus session and releases their tasks.
    /// </summary>
    public async Task LeaveSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId)
                ?? throw new NotFoundException("You are not in this session.");
            if (participant.LeftAt is not null)
            {
                return;
            }

            participant.LeftAt = _clock.UtcNow;
            var newHostId = session.HostUserId;
            if (session.HostUserId == userId)
            {
                var next = session.Participants
                    .Where(p => p.UserId != userId && p.LeftAt is null)
                    .OrderBy(p => p.JoinedAt)
                    .ThenBy(p => p.ParticipantId)
                    .FirstOrDefault();
                session.HostUserId = next?.UserId;
                newHostId = session.HostUserId;
            }

            await _uow.SaveChangesAsync(cancellationToken);
            await SafeNotifyAsync(() => _notifier.NotifyParticipantLeftAsync(sessionId, userId, cancellationToken), "participant left");
            if (newHostId != userId)
            {
                await SafeNotifyAsync(() => _notifier.NotifyHostChangedAsync(sessionId, newHostId ?? string.Empty, cancellationToken), "host changed");
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Ends a focus session, ranks the results, and notifies the participants.
    /// </summary>
    public async Task<SessionCloseResultDto> CloseSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var gate = SessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(cancellationToken);
            try
            {
                var session = await LoadSessionAsync(sessionId, cancellationToken);
                await EnsureCanCloseAsync(session, userId, cancellationToken);
                if (session.Status == SessionStatus.Closed)
                {
                    throw new ConflictException("This session is already closed.", "session_closed");
                }

                var now = _clock.UtcNow;
                var ranked = await _uow.ExecuteInTransactionAsync(async ct =>
                {
                    var ordered = session.Participants
                        .OrderByDescending(p => p.SessionTasks.Count(st => st.IsChecked))
                        .ThenBy(p => p.JoinedAt)
                        .ThenBy(p => p.ParticipantId)
                        .ToList();
                    var rankedList = RankingCalculator.Rank(ordered, p => p.SessionTasks.Count(st => st.IsChecked));

                    foreach (var (participant, rank) in rankedList)
                    {
                        participant.TasksCompleted = participant.SessionTasks.Count(st => st.IsChecked);
                        participant.SessionRank = rank;
                    }

                    if (session.TeamId.HasValue)
                    {
                        foreach (var participant in session.Participants)
                        {
                            var member = await _uow.Teams.GetMembershipAsync(session.TeamId.Value, participant.UserId, ct);
                            if (member is not null)
                            {
                                member.TotalCompleted += participant.TasksCompleted;
                            }
                        }
                    }

                    session.Status = SessionStatus.Closed;
                    session.EndedAt = now;
                    await _uow.SaveChangesAsync(ct);
                    return rankedList;
                }, cancellationToken);

                var results = ranked
                    .Select(r => new SessionResultDto(r.Item.UserId, r.Item.User.FullName, r.Item.TasksCompleted, r.Rank))
                    .OrderBy(r => r.Rank)
                    .ThenBy(r => r.UserId)
                    .ToList();

                if (session.TeamId.HasValue)
                {
                    var leaderboard = await GetLeaderboardCoreAsync(session.TeamId.Value, cancellationToken);
                    await SafeNotifyAsync(() => _notifier.NotifySessionClosedAsync(session.TeamId.Value, sessionId, results, leaderboard, cancellationToken), "session closed");
                    await SafeNotifyAsync(() => _notifier.NotifyLeaderboardAsync(session.TeamId.Value, leaderboard, cancellationToken), "leaderboard updated");
                }

                return new SessionCloseResultDto(sessionId, results);
            }
            finally
            {
                gate.Release();
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<TimerStateDto> GetTimerAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            var result = await AdvanceSessionAsync(session, _clock.UtcNow, true, cancellationToken);
            return result.State;
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Applies a timer action (pause, resume, skip, or stop) to a session.
    /// </summary>
    public async Task<TimerStateDto> TimerActionAsync(string userId, int sessionId, TimerActionRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var gate = SessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(cancellationToken);
            try
            {
                var session = await LoadSessionAsync(sessionId, cancellationToken);
                await EnsureCanControlAsync(session, userId, cancellationToken);
                if (session.Status != SessionStatus.Active)
                {
                    throw new ConflictException("This session has ended.", "session_closed");
                }

                var now = _clock.UtcNow;
                var advance = await AdvanceSessionAsync(session, now, false, cancellationToken);
                var snapshot = advance.Snapshot;
                var action = request.Action?.Trim().ToLowerInvariant();

                switch (action)
                {
                    case "pause":
                        snapshot = TimerStateCalculator.Pause(snapshot, now);
                        break;
                    case "resume":
                        snapshot = TimerStateCalculator.Resume(snapshot, now);
                        break;
                    case "skipbreak":
                        if (session.TimerMode != TimerMode.Pomodoro)
                        {
                            throw new ValidationException("Skip break is only available in Pomodoro sessions.");
                        }

                        if (snapshot.Phase == SessionPhase.Focus)
                        {
                            throw new ValidationException("The session is not on a break.");
                        }

                        snapshot = TimerStateCalculator.SkipBreak(snapshot, now);
                        break;
                    default:
                        throw new ValidationException("Action must be pause, resume or skipBreak.", new { field = "action" });
                }

                snapshot.ApplyTo(session);
                session.LastTimerActionByUserId = userId;
                session.LastTimerAction = action == "skipbreak" ? "skipBreak" : action;
                session.LastTimerActionAt = now;
                await _uow.SaveChangesAsync(cancellationToken);
                var state = TimerStateCalculator.BuildState(snapshot, now);
                await SafeNotifyAsync(() => _notifier.NotifyTimerStateAsync(sessionId, state, cancellationToken), "timer state");

                if (action == "skipbreak")
                {
                    await SafeNotifyAsync(() => _notifier.NotifyPhaseChangedAsync(sessionId,
                        new PhaseChangedDto(snapshot.Phase.ToString(), "Break skipped. Back to focus."), cancellationToken), "phase changed");
                }

                return state;
            }
            finally
            {
                gate.Release();
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Adds a personal task to a session's task box.
    /// </summary>
    public async Task<SessionTaskDto> AddTaskAsync(string userId, int sessionId, AddSessionTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            if (session.Status != SessionStatus.Active)
            {
                throw new ConflictException("This session has ended.", "session_closed");
            }

            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId && p.LeftAt is null)
                ?? throw new ForbiddenException("Enter the session before adding tasks.");

            TaskItem task;
            if (request.TaskId.HasValue)
            {
                task = await _uow.Tasks.GetOwnedAsync(userId, request.TaskId.Value, cancellationToken)
                    ?? throw new NotFoundException("Task not found.");
                if (task.IsDone)
                {
                    throw new ValidationException("Completed tasks cannot be added to a session.");
                }

                if (participant.SessionTasks.Any(st => st.TaskId == task.TaskId))
                {
                    throw new ConflictException("This task is already in your box.", "task_in_box");
                }
            }
            else
            {
                task = new TaskItem
                {
                    UserId = userId,
                    Title = InputValidator.RequiredText(request.Title, "Title", 1, 200),
                    Priority = InputValidator.Priority(request.Priority),
                    DueDate = request.DueDate ?? DateOnly.FromDateTime(_clock.UtcNow),
                    IsDone = false,
                    CreatedAt = _clock.UtcNow
                };
                await _uow.Tasks.AddAsync(task, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
            }

            var sessionTask = new SessionTask
            {
                ParticipantId = participant.ParticipantId,
                TaskId = task.TaskId,
                Task = task,
                IsChecked = false
            };
            participant.SessionTasks.Add(sessionTask);
            await _uow.SaveChangesAsync(cancellationToken);

            var dto = ToSessionTaskDto(sessionTask, task);
            await BroadcastBoxAsync(sessionId, participant, cancellationToken);
            return dto;
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Marks a session task as done or not done.
    /// </summary>
    public async Task<SessionTaskDto> CheckTaskAsync(string userId, int sessionId, int taskId, CheckSessionTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            if (session.Status != SessionStatus.Active)
            {
                throw new ConflictException("This session has ended.", "session_closed");
            }

            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId && p.LeftAt is null)
                ?? throw new ForbiddenException("Enter the session before editing your box.");
            var sessionTask = participant.SessionTasks.FirstOrDefault(st => st.TaskId == taskId)
                ?? throw new NotFoundException("This task is not in your box.");

            sessionTask.IsChecked = request.IsChecked;
            sessionTask.CheckedAt = request.IsChecked ? _clock.UtcNow : null;
            sessionTask.Task.IsDone = request.IsChecked;
            sessionTask.Task.CompletedAt = request.IsChecked ? _clock.UtcNow : null;
            await _uow.SaveChangesAsync(cancellationToken);

            await BroadcastBoxAsync(sessionId, participant, cancellationToken);
            return ToSessionTaskDto(sessionTask, sessionTask.Task);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task RemoveTaskAsync(string userId, int sessionId, int taskId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            if (session.Status != SessionStatus.Active)
            {
                throw new ConflictException("This session has ended.", "session_closed");
            }

            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId && p.LeftAt is null)
                ?? throw new ForbiddenException("Enter the session before editing your box.");
            var sessionTask = participant.SessionTasks.FirstOrDefault(st => st.TaskId == taskId)
                ?? throw new NotFoundException("This task is not in your box.");

            participant.SessionTasks.Remove(sessionTask);
            _uow.SessionTasks.Remove(sessionTask);
            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastBoxAsync(sessionId, participant, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// The team owner or session host drops a task into a member's box with a
    /// priority he sets. The member still has to accept it before it counts.
    /// </summary>
    public async Task<SessionTaskDto> AssignTaskToParticipantAsync(string userId, int sessionId, AssignSessionTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureTeamSession(session);
            EnsureActive(session);
            if (session.HostUserId != userId && session.Team?.OwnerId != userId)
            {
                throw new ForbiddenException("Only the session host or team owner can assign tasks.");
            }

            var assigneeId = request.AssigneeUserId?.Trim();
            if (string.IsNullOrWhiteSpace(assigneeId))
            {
                throw new ValidationException("Choose the participant this task is for.", new { field = "assigneeUserId" });
            }

            var target = session.Participants.FirstOrDefault(p => p.UserId == assigneeId && p.LeftAt is null)
                ?? throw new NotFoundException("That member is not in this session.");
            var assigner = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            var now = _clock.UtcNow;

            var task = new TaskItem
            {
                UserId = assigneeId,
                Title = InputValidator.RequiredText(request.Title, "Title", 1, 200),
                Priority = InputValidator.Priority(request.Priority),
                DueDate = DateOnly.FromDateTime(now),
                IsDone = false,
                CreatedAt = now
            };
            await _uow.Tasks.AddAsync(task, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var sessionTask = new SessionTask
            {
                ParticipantId = target.ParticipantId,
                TaskId = task.TaskId,
                Task = task,
                IsChecked = false,
                AssignedByUserId = userId,
                AssignedBy = assigner,
                AssignmentStatus = TaskAssignmentStatus.Pending,
                AssignedAt = now
            };
            target.SessionTasks.Add(sessionTask);
            await _uow.SaveChangesAsync(cancellationToken);

            await SafeNotifyAsync(() => _notifications.NotifyTaskAssignedAsync(
                assigneeId,
                assigner.FullName,
                session.Team?.TeamName ?? string.Empty,
                task.Title,
                session.TeamId ?? 0,
                cancellationToken), "task assigned");
            await BroadcastBoxAsync(sessionId, target, cancellationToken);
            return ToSessionTaskDto(sessionTask, task);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// The member accepts or rejects a task the host put in his box. A rejected
    /// assignment leaves the box, and the task it created goes with it.
    /// </summary>
    public async Task<SessionTaskDto?> RespondToAssignedTaskAsync(string userId, int sessionId, int taskId, RespondSessionTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureActive(session);
            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId && p.LeftAt is null)
                ?? throw new ForbiddenException("Enter the session before editing your box.");
            var sessionTask = participant.SessionTasks.FirstOrDefault(st => st.TaskId == taskId)
                ?? throw new NotFoundException("This task is not in your box.");
            if (sessionTask.AssignedByUserId is null || sessionTask.AssignmentStatus is null)
            {
                throw new ValidationException("This task was not assigned to you.");
            }

            var action = request.Action?.Trim().ToLowerInvariant();
            switch (action)
            {
                case "accept":
                    sessionTask.AssignmentStatus = TaskAssignmentStatus.Accepted;
                    sessionTask.RespondedAt = _clock.UtcNow;
                    if (request.Priority is not null)
                    {
                        sessionTask.MemberPriority = InputValidator.Priority(request.Priority);
                    }

                    await _uow.SaveChangesAsync(cancellationToken);
                    await BroadcastBoxAsync(sessionId, participant, cancellationToken);
                    return ToSessionTaskDto(sessionTask, sessionTask.Task);
                case "reject":
                    var rejected = sessionTask.Task;
                    participant.SessionTasks.Remove(sessionTask);
                    _uow.SessionTasks.Remove(sessionTask);
                    await _uow.SaveChangesAsync(cancellationToken);
                    _uow.Tasks.Remove(rejected);
                    await _uow.SaveChangesAsync(cancellationToken);
                    await BroadcastBoxAsync(sessionId, participant, cancellationToken);
                    return null;
                default:
                    throw new ValidationException("Action must be accept or reject.", new { field = "action" });
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>The member sets the priority that matters to him on a task he accepted.</summary>
    public async Task<SessionTaskDto> SetAssignedTaskPriorityAsync(string userId, int sessionId, int taskId, SetSessionTaskPriorityRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureActive(session);
            var participant = session.Participants.FirstOrDefault(p => p.UserId == userId && p.LeftAt is null)
                ?? throw new ForbiddenException("Enter the session before editing your box.");
            var sessionTask = participant.SessionTasks.FirstOrDefault(st => st.TaskId == taskId)
                ?? throw new NotFoundException("This task is not in your box.");
            if (sessionTask.AssignedByUserId is null)
            {
                throw new ValidationException("This task was not assigned to you.");
            }

            if (sessionTask.AssignmentStatus != TaskAssignmentStatus.Accepted)
            {
                throw new ValidationException("Accept the task before setting your own priority.");
            }

            sessionTask.MemberPriority = InputValidator.Priority(request.Priority);
            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastBoxAsync(sessionId, participant, cancellationToken);
            return ToSessionTaskDto(sessionTask, sessionTask.Task);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<ActiveSessionDto?> GetActiveSessionAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await _uow.Sessions.GetActiveForUserAsync(userId, cancellationToken);
            if (session is null)
            {
                return null;
            }

            var participants = await _uow.Sessions.GetParticipantsAsync(session.SessionId, cancellationToken);
            return new ActiveSessionDto(
                session.SessionId,
                session.TeamId,
                session.Team?.TeamName,
                session.TimerMode.ToString(),
                session.Status.ToString(),
                participants.Count(p => p.LeftAt is null),
                session.StartedAt);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Moves all active timers forward when a phase ends; used by the background worker.
    /// </summary>
    public async Task AdvanceActiveTimersAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sessions = await _uow.Sessions.GetActivePomodoroSessionsAsync(cancellationToken);
            foreach (var session in sessions)
            {
                var gate = SessionLocks.GetOrAdd(session.SessionId, _ => new SemaphoreSlim(1, 1));
                await gate.WaitAsync(cancellationToken);
                try
                {
                    if (session.Status != SessionStatus.Active)
                    {
                        continue;
                    }

                    var result = await AdvanceSessionAsync(session, _clock.UtcNow, true, cancellationToken);
                    if (result.PhaseTransitions.Count > 0)
                    {
                        var phase = result.Snapshot.Phase;
                        var payload = new PhaseChangedDto(phase.ToString(), TimerStateCalculator.PhaseMessage(phase));
                        await SafeNotifyAsync(() => _notifier.NotifyPhaseChangedAsync(session.SessionId, payload, cancellationToken), "phase changed");
                        await SafeNotifyAsync(() => _notifier.NotifyTimerStateAsync(session.SessionId, result.State, cancellationToken), "timer state");
                    }
                }
                finally
                {
                    gate.Release();
                }
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<IReadOnlyList<TeamTaskDto>> GetSharedTasksAsync(string userId, int sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureTeamSession(session);
            return await _teams.GetTeamTasksAsync(userId, session.TeamId!.Value, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<TeamTaskDto> AddSharedTaskAsync(string userId, int sessionId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureTeamSession(session);
            EnsureActive(session);
            return await _teams.CreateTeamTaskAsync(userId, session.TeamId!.Value, request, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<TeamTaskDto> UpdateSharedTaskAsync(string userId, int sessionId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureTeamSession(session);
            EnsureActive(session);
            return await _teams.UpdateTeamTaskAsync(userId, session.TeamId!.Value, teamTaskId, request, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task DeleteSharedTaskAsync(string userId, int sessionId, int teamTaskId, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureTeamSession(session);
            EnsureActive(session);
            await _teams.DeleteTeamTaskAsync(userId, session.TeamId!.Value, teamTaskId, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Sends a new message.
    /// </summary>
    public async Task<MessageDto> SendMessageAsync(string userId, int sessionId, SendMessageRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var session = await LoadSessionAsync(sessionId, cancellationToken);
            await EnsureCanAccessAsync(session, userId, cancellationToken);
            EnsureTeamSession(session);
            return await _teams.SendMessageAsync(userId, session.TeamId!.Value, request, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private async Task<SessionDto> GetSessionCoreAsync(string userId, int sessionId, CancellationToken cancellationToken)
    {
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        await EnsureCanAccessAsync(session, userId, cancellationToken);
        var advance = await AdvanceSessionAsync(session, _clock.UtcNow, true, cancellationToken);
        var participants = session.Participants
            .Where(p => p.LeftAt is null)
            .OrderBy(p => p.JoinedAt)
            .ThenBy(p => p.ParticipantId)
            .Select(p => BuildParticipantDto(p, userId, session.HostUserId))
            .ToList();

        var shared = session.TeamId.HasValue
            ? (await _uow.Teams.GetTasksAsync(session.TeamId.Value, cancellationToken)).Select(TeamMapper.ToDto).ToList()
            : new List<TeamTaskDto>();

        var hostName = session.HostUser?.FullName
            ?? session.Participants.FirstOrDefault(p => p.UserId == session.HostUserId)?.User.FullName;

        if (string.IsNullOrWhiteSpace(hostName) && !string.IsNullOrWhiteSpace(session.HostUserId))
        {
            hostName = (await _uow.Users.GetByIdAsync(session.HostUserId, cancellationToken))?.FullName;
        }

        hostName ??= session.StartedByUser.FullName;

        return new SessionDto(
            session.SessionId,
            session.TeamId,
            session.Team?.TeamName,
            session.TimerMode.ToString(),
            session.Status.ToString(),
            session.HostUserId,
            hostName,
            session.StartedBy,
            session.StartedByUser.FullName,
            session.StartedAt,
            session.HostUserId == userId,
            session.Team?.OwnerId == userId,
            session.Status == SessionStatus.Active && (session.TeamId is null ? session.StartedBy == userId : session.HostUserId == userId),
            advance.State,
            participants,
            shared);
    }

    private async Task<FocusSession> LoadSessionAsync(int sessionId, CancellationToken cancellationToken)
    {
        var session = await _uow.Sessions.GetWithDetailsAsync(sessionId, cancellationToken)
            ?? throw new NotFoundException("Session not found.");
        return session;
    }

    private async Task EnsureCanAccessAsync(FocusSession session, string userId, CancellationToken cancellationToken)
    {
        if (session.TeamId is null)
        {
            if (session.StartedBy != userId)
            {
                throw new ForbiddenException("This is not your session.");
            }

            return;
        }

        if (await _uow.Teams.GetMembershipAsync(session.TeamId.Value, userId, cancellationToken) is null)
        {
            throw new ForbiddenException("Only team members can enter this session.");
        }
    }

    private async Task EnsureCanCloseAsync(FocusSession session, string userId, CancellationToken cancellationToken)
    {
        await EnsureCanAccessAsync(session, userId, cancellationToken);
        if (session.TeamId is null)
        {
            if (session.StartedBy != userId)
            {
                throw new ForbiddenException("Only the session starter can close it.");
            }

            return;
        }

        if (session.HostUserId != userId)
        {
            throw new ForbiddenException("Only the host can close this session.");
        }
    }

    /// <summary>
    /// Every participant may pause or resume the timer; the session records who
    /// did it so the whole room can see it.
    /// </summary>
    private async Task EnsureCanControlAsync(FocusSession session, string userId, CancellationToken cancellationToken)
    {
        await EnsureCanAccessAsync(session, userId, cancellationToken);
        if (session.TeamId is null)
        {
            if (session.StartedBy != userId)
            {
                throw new ForbiddenException("Only the session starter can control the timer.");
            }

            return;
        }

        if (session.Participants.All(p => p.UserId != userId || p.LeftAt is not null))
        {
            throw new ForbiddenException("Enter the session before controlling the timer.");
        }
    }

    private static void EnsureTeamSession(FocusSession session)
    {
        if (session.TeamId is null)
        {
            throw new ValidationException("This action is only available in a team session.");
        }
    }

    private static void EnsureActive(FocusSession session)
    {
        if (session.Status != SessionStatus.Active)
        {
            throw new ConflictException("This session has ended.", "session_closed");
        }
    }

    private async Task<TimerAdvanceResult> AdvanceSessionAsync(FocusSession session, DateTime now, bool save, CancellationToken cancellationToken)
    {
        var snapshot = TimerSessionSnapshot.FromEntity(session);
        var result = TimerStateCalculator.Advance(snapshot, now);
        if (result.Snapshot == snapshot)
        {
            return result;
        }

        result.Snapshot.ApplyTo(session);
        if (save)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private async Task AttachTasksAsync(SessionParticipant participant, string userId, IReadOnlyCollection<int>? taskIds, CancellationToken cancellationToken)
    {
        var tasks = new List<TaskItem>();
        if (taskIds is { Count: > 0 })
        {
            foreach (var taskId in taskIds.Distinct())
            {
                var task = await _uow.Tasks.GetOwnedAsync(userId, taskId, cancellationToken)
                    ?? throw new NotFoundException($"Task {taskId} was not found.");
                if (task.IsDone)
                {
                    throw new ValidationException("Completed tasks cannot be added to a session.");
                }

                tasks.Add(task);
            }
        }
        else
        {
            tasks = await _uow.Tasks.GetOpenDueAsync(userId, DateOnly.FromDateTime(_clock.UtcNow), cancellationToken);
        }

        var existing = participant.SessionTasks.Select(st => st.TaskId).ToHashSet();
        foreach (var task in tasks.Where(t => !t.IsDone && !existing.Contains(t.TaskId)))
        {
            participant.SessionTasks.Add(new SessionTask
            {
                ParticipantId = participant.ParticipantId,
                TaskId = task.TaskId,
                Task = task,
                IsChecked = false
            });
        }
    }

    private async Task BroadcastBoxAsync(int sessionId, SessionParticipant participant, CancellationToken cancellationToken)
    {
        var tasks = participant.SessionTasks
            .OrderBy(st => st.MemberPriority ?? st.Task.Priority)
            .ThenBy(st => st.TaskId)
            .Select(st => ToSessionTaskDto(st, st.Task))
            .ToList();
        await SafeNotifyAsync(() => _notifier.NotifyBoxChangedAsync(sessionId, participant.UserId, tasks, cancellationToken), "box changed");
    }

    private SessionParticipantDto BuildParticipantDto(SessionParticipant participant, string currentUserId, string? hostUserId)
    {
        var tasks = participant.SessionTasks
            .OrderBy(st => st.MemberPriority ?? st.Task.Priority)
            .ThenBy(st => st.TaskId)
            .Select(st => ToSessionTaskDto(st, st.Task))
            .ToList();

        return new SessionParticipantDto(
            participant.UserId,
            participant.User.FullName,
            ApiUrls.Avatar(participant.UserId, participant.User.ProfileImage),
            participant.JoinedAt,
            participant.LeftAt,
            participant.UserId == currentUserId,
            participant.UserId == hostUserId,
            tasks);
    }

    private static SessionTaskDto ToSessionTaskDto(SessionTask sessionTask, TaskItem task) => new(
        task.TaskId,
        task.Title,
        (sessionTask.MemberPriority ?? task.Priority).ToString(),
        sessionTask.IsChecked,
        sessionTask.CheckedAt,
        task.Priority.ToString(),
        sessionTask.MemberPriority?.ToString(),
        sessionTask.AssignmentStatus?.ToString(),
        sessionTask.AssignedByUserId,
        sessionTask.AssignedBy?.FullName,
        sessionTask.AssignedAt,
        sessionTask.RespondedAt);

    private async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardCoreAsync(int teamId, CancellationToken cancellationToken)
    {
        var members = await _uow.Teams.GetLeaderboardAsync(teamId, cancellationToken);
        var ranked = RankingCalculator.Rank(members, m => m.TotalCompleted);
        return ranked.Select(r => TeamMapper.ToLeaderboardDto(r.Item, r.Rank)).ToList();
    }

    private async Task SafeNotifyAsync(Func<Task> action, string operation)
    {
        try
        {
            await action();
        }
        catch (System.Exception ex)
        {
            Logger.LogWarning(ex, "Real-time notification failed for {Operation}.", operation);
        }
    }
}
