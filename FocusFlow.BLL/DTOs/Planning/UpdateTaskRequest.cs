namespace FocusFlow.BLL.DTOs.Planning;

public record UpdateTaskRequest(string Title, string Priority, DateOnly DueDate, string? Quadrant = null);
