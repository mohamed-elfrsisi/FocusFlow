namespace FocusFlow.BLL.Services.Abstractions.Planning;

public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(string userId, DateOnly? date, string? status, CancellationToken cancellationToken = default);
    Task<TaskDto> CreateTaskAsync(string userId, CreateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> UpdateTaskAsync(string userId, int taskId, UpdateTaskRequest request, CancellationToken cancellationToken = default);
    Task<TaskDto> SetDoneAsync(string userId, int taskId, SetTaskDoneRequest request, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(string userId, int taskId, CancellationToken cancellationToken = default);
}
