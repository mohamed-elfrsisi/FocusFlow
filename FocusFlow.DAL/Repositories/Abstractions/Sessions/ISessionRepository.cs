namespace FocusFlow.DAL.Repositories.Abstractions.Sessions;

public interface ISessionRepository : IGenericRepository<FocusSession>
{
    Task<FocusSession?> GetWithDetailsAsync(int sessionId, CancellationToken cancellationToken = default);
    Task<FocusSession?> GetActiveForTeamAsync(int teamId, CancellationToken cancellationToken = default);
    Task<FocusSession?> GetActiveForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveSoloAsync(string userId, CancellationToken cancellationToken = default);
    Task<SessionParticipant?> GetParticipantAsync(int sessionId, string userId, CancellationToken cancellationToken = default);
    Task<List<FocusSession>> GetActivePomodoroSessionsAsync(CancellationToken cancellationToken = default);
    Task<FocusSession?> GetLastClosedTeamSessionAsync(int teamId, CancellationToken cancellationToken = default);
    Task<List<FocusSession>> GetActiveForTeamsAsync(IReadOnlyCollection<int> teamIds, CancellationToken cancellationToken = default);
    Task<List<SessionParticipant>> GetParticipantsAsync(int sessionId, CancellationToken cancellationToken = default);
}
