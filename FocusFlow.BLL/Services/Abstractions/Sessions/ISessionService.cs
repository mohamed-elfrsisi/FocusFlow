namespace FocusFlow.BLL.Services.Abstractions.Sessions;

public interface ISessionService
{
    Task<SessionDto> CreateSessionAsync(string userId, CreateSessionRequest request, CancellationToken cancellationToken = default);
    Task<SessionDto> GetSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
    Task<SessionDto> JoinSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
    Task LeaveSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
    Task<SessionCloseResultDto> CloseSessionAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TimerStateDto> GetTimerAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TimerStateDto> TimerActionAsync(string userId, int sessionId, TimerActionRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> AddTaskAsync(string userId, int sessionId, AddSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> CheckTaskAsync(string userId, int sessionId, int taskId, CheckSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task RemoveTaskAsync(string userId, int sessionId, int taskId, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> AssignTaskToParticipantAsync(string userId, int sessionId, AssignSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto?> RespondToAssignedTaskAsync(string userId, int sessionId, int taskId, RespondSessionTaskRequest request, CancellationToken cancellationToken = default);
    Task<SessionTaskDto> SetAssignedTaskPriorityAsync(string userId, int sessionId, int taskId, SetSessionTaskPriorityRequest request, CancellationToken cancellationToken = default);
    Task<ActiveSessionDto?> GetActiveSessionAsync(string userId, CancellationToken cancellationToken = default);
    Task AdvanceActiveTimersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeamTaskDto>> GetSharedTasksAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> AddSharedTaskAsync(string userId, int sessionId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task<TeamTaskDto> UpdateSharedTaskAsync(string userId, int sessionId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default);
    Task DeleteSharedTaskAsync(string userId, int sessionId, int teamTaskId, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(string userId, int sessionId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task<SessionDto> GetRoomForConnectionAsync(string userId, int sessionId, CancellationToken cancellationToken = default);
}
