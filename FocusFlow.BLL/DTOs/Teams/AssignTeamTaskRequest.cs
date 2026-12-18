namespace FocusFlow.BLL.DTOs.Teams;

/// <summary>
/// Owner assigns a task to one member. Send <paramref name="TeamTaskId"/> to
/// hand an existing shared task to a member, or leave it null to create a new
/// assigned task.
/// </summary>
public record AssignTeamTaskRequest(string? AssigneeUserId, string? Title, string? Priority, int? TeamTaskId);
