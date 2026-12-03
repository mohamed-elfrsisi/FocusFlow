namespace FocusFlow.BLL.Services.Abstraction;

public interface ISessionService
{
    Task<SessionDto> CreateSessionAsync(int userId, CreateSessionRequest request, CancellationToken cancellationToken = default);
    Task<SessionDto> GetSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<SessionDto> JoinSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task LeaveSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<SessionCloseResultDto> CloseSessionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TimerStateDto> GetTimerAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TimerStateDto> TimerActionAsync(int userId, int sessionId, TimerActionRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> AddTaskAsync(int userId, int sessionId, AddSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> CheckTaskAsync(int userId, int sessionId, int taskId, CheckSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task RemoveTaskAsync(int userId, int sessionId, int taskId, CancellationToken cancellationToken = default);
    Task<ActiveSessionDto?> GetActiveSessionAsync(int userId, CancellationToken cancellationToken = default);
    Task AdvanceActiveTimersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamTaskDto>> GetSharedTasksAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> AddSharedTaskAsync(int userId, int sessionId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> UpdateSharedTaskAsync(int userId, int sessionId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task DeleteSharedTaskAsync(int userId, int sessionId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(int userId, int sessionId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<SessionDto> GetRoomForConnectionAsync(int userId, int sessionId, CancellationToken cancellationToken = default);
}
