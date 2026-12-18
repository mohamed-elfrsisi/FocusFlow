namespace FocusFlow.BLL.DTOs.Sessions;

/// <summary>
/// One task in a participant's focus box. <paramref name="Priority"/> is the
/// effective priority the box groups by: the member's own priority once he
/// accepted an assignment, otherwise the priority it was created with.
/// </summary>
public record SessionTaskDto(
    int TaskId,
    string Title,
    string Priority,
    bool IsChecked,
    DateTime? CheckedAt,
    string OwnerPriority,
    string? MemberPriority,
    string? AssignmentStatus,
    string? AssignedByUserId,
    string? AssignedByName,
    DateTime? AssignedAt,
    DateTime? RespondedAt);
