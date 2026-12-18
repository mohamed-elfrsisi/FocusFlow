namespace FocusFlow.DAL.Repositories.Implementations.Sessions;

public class SessionRepository : GenericRepository<FocusSession>, ISessionRepository
{
    public SessionRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<FocusSession?> GetWithDetailsAsync(int sessionId, CancellationToken cancellationToken = default)
        => Set.AsSplitQuery()
            .Include(s => s.Team).ThenInclude(t => t!.Owner)
            .Include(s => s.StartedByUser)
            .Include(s => s.HostUser)
            .Include(s => s.Participants).ThenInclude(p => p.User)
            .Include(s => s.Participants).ThenInclude(p => p.SessionTasks).ThenInclude(st => st.Task)
            .Include(s => s.Participants).ThenInclude(p => p.SessionTasks).ThenInclude(st => st.AssignedBy)
            .Include(s => s.LastTimerActionByUser)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken);

    public Task<FocusSession?> GetActiveForTeamAsync(int teamId, CancellationToken cancellationToken = default)
        => Set.Include(s => s.StartedByUser)
            .Include(s => s.HostUser)
            .FirstOrDefaultAsync(s => s.TeamId == teamId && s.Status == SessionStatus.Active, cancellationToken);

    public Task<FocusSession?> GetActiveForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Set.AsSplitQuery()
            .Include(s => s.Team)
            .Include(s => s.HostUser)
            .Include(s => s.StartedByUser)
            .Where(s => s.Status == SessionStatus.Active &&
                        (s.TeamId == null && s.StartedBy == userId ||
                         s.TeamId != null && s.Team!.Members.Any(m => m.UserId == userId)))
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasActiveSoloAsync(string userId, CancellationToken cancellationToken = default)
        => Set.AnyAsync(s => s.TeamId == null && s.StartedBy == userId && s.Status == SessionStatus.Active, cancellationToken);

    public Task<SessionParticipant?> GetParticipantAsync(int sessionId, string userId, CancellationToken cancellationToken = default)
        => Context.SessionParticipants
            .Include(p => p.SessionTasks).ThenInclude(st => st.Task)
            .Include(p => p.SessionTasks).ThenInclude(st => st.AssignedBy)
            .FirstOrDefaultAsync(p => p.SessionId == sessionId && p.UserId == userId, cancellationToken);

    public Task<List<FocusSession>> GetActivePomodoroSessionsAsync(CancellationToken cancellationToken = default)
        => Set.Where(s => s.Status == SessionStatus.Active && s.TimerMode == TimerMode.Pomodoro)
            .ToListAsync(cancellationToken);

    public Task<FocusSession?> GetLastClosedTeamSessionAsync(int teamId, CancellationToken cancellationToken = default)
        => Set.AsSplitQuery()
            .Include(s => s.Participants).ThenInclude(p => p.User)
            .Where(s => s.TeamId == teamId && s.Status == SessionStatus.Closed)
            .OrderByDescending(s => s.EndedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<FocusSession>> GetActiveForTeamsAsync(IReadOnlyCollection<int> teamIds, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Where(s => s.TeamId != null && teamIds.Contains(s.TeamId.Value) && s.Status == SessionStatus.Active)
            .ToListAsync(cancellationToken);

    public Task<List<SessionParticipant>> GetParticipantsAsync(int sessionId, CancellationToken cancellationToken = default)
        => Context.SessionParticipants.AsNoTracking()
            .Include(p => p.User)
            .Include(p => p.SessionTasks)
            .Where(p => p.SessionId == sessionId)
            .ToListAsync(cancellationToken);
}
