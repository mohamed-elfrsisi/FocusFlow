namespace FocusFlow.BLL.DTOs.Administration.Teams;

// ---------------------------------------------------------------------------
// Teams
// ---------------------------------------------------------------------------

public record AdminTeamListItemDto(
    int TeamId,
    string TeamName,
    string OwnerName,
    string OwnerEmail,
    int MemberCount,
    DateTime CreatedAt,
    int TotalMessages,
    double StudyHours,
    int CompletedTasks,
    int ReportCount,
    string Status);
