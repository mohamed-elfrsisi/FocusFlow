namespace FocusFlow.BLL.DTOs.Planning;

public record CreateTaskRequest(string Title, string Priority, DateOnly DueDate, string? Quadrant = null);
