namespace FocusFlow.BLL.DTOs.Sessions;

/// <summary>The session host drops a task into another participant's focus box.</summary>
public record AssignSessionTaskRequest(string? AssigneeUserId, string? Title, string? Priority);
