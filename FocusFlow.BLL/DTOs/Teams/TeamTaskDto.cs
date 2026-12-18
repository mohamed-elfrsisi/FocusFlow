namespace FocusFlow.BLL.DTOs.Teams;

/// <summary>
/// A task in a team's shared box. <paramref name="Priority"/> is the priority
/// the card is shown under: the assignee's own priority once he accepted,
/// otherwise the priority the owner set. <paramref name="OwnerPriority"/> keeps
/// the owner's choice visible, and the assignment fields are null on plain
/// shared tasks that belong to nobody in particular.
/// </summary>
public record TeamTaskDto(
    int TeamTaskId,
    int TeamId,
    string Title,
    string Priority,
    bool IsDone,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    string OwnerPriority,
    string? MemberPriority,
    string? AssignmentStatus,
    string? AssignedToUserId,
    string? AssignedToName,
    string? AssignedByName,
    DateTime? AssignedAt,
    DateTime? RespondedAt);
