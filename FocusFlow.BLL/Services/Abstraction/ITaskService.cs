namespace FocusFlow.BLL.Services.Abstraction;

public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(int userId, DateOnly? date, string? status, CancellationToken cancellationToken = default);
    Task<TaskDto> CreateTaskAsync(int userId, CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> UpdateTaskAsync(int userId, int taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> SetDoneAsync(int userId, int taskId, SetTaskDoneRequest request, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(int userId, int taskId, CancellationToken cancellationToken = default);
}
