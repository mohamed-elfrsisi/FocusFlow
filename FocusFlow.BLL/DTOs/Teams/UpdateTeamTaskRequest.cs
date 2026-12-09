namespace FocusFlow.BLL.DTOs.Teams;

public record UpdateTeamTaskRequest(string? Title, string? Priority, bool? IsDone);
