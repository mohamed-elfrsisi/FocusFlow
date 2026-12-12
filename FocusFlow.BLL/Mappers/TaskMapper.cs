namespace FocusFlow.BLL.Mappers;

public static class TaskMapper
{
    public static TaskDto ToDto(TaskItem task) => new(
        task.TaskId,
        task.Title,
        task.Priority.ToString(),
        task.DueDate,
        task.IsDone,
        task.CompletedAt,
        task.CreatedAt,
        task.Quadrant);
}
