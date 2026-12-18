namespace FocusFlow.BLL.DTOs.Sessions;

/// <summary>Action is accept or reject; Priority optionally sets the member's own priority on accept.</summary>
public record RespondSessionTaskRequest(string Action, string? Priority);
