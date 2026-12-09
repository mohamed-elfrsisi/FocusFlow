namespace FocusFlow.BLL.DTOs.Administration.Teams;

public record AdminTeamDetailDto(
    int TeamId,
    string TeamName,
    string StudyMode,
    string AccessMode,
    string OwnerName,
    string OwnerEmail,
    DateTime CreatedAt,
    bool IsLocked,
    string? LockReason,
    bool IsOwnerless,
    int MemberCount,
    int TotalMessages,
    double StudyHours,
    int CompletedTeamTasks,
    int TotalTeamTasks,
    int ReportCount,
    IReadOnlyList<AdminTeamMemberDto> Members,
    IReadOnlyList<AdminReportListItemDto> Reports,
    IReadOnlyList<AdminAuditLogDto> AuditHistory);
