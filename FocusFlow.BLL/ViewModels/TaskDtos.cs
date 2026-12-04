namespace FocusFlow.BLL.ViewModels;

public record TaskDto(int TaskId, string Title, string Priority, DateOnly DueDate, bool IsDone, DateTime? CompletedAt, DateTime CreatedAt);
public record CreateTaskRequest(string Title, string Priority, DateOnly DueDate);
public record UpdateTaskRequest(string Title, string Priority, DateOnly DueDate);
public record SetTaskDoneRequest(bool IsDone);
