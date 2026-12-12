namespace FocusFlow.BLL.DTOs.Planning;

public record TaskDto(int TaskId, string Title, string Priority, DateOnly DueDate, bool IsDone, DateTime? CompletedAt, DateTime CreatedAt, string? Quadrant = null);
