namespace FocusFlow.BLL.DTOs.Teams;

public record TeamTaskDto(int TeamTaskId, int TeamId, string Title, string Priority, bool IsDone, DateTime CreatedAt, DateTime? CompletedAt);
