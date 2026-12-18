namespace FocusFlow.BLL.DTOs.Teams;

/// <summary>Action is accept or reject; Priority optionally sets the member's own priority on accept.</summary>
public record RespondTeamTaskRequest(string Action, string? Priority);
