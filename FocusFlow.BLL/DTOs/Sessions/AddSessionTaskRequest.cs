namespace FocusFlow.BLL.DTOs.Sessions;

public record AddSessionTaskRequest(string? Title, string? Priority, DateOnly? DueDate, int? TaskId);
