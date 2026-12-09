namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminReportDetailDto(
    AdminReportListItemDto Report,
    string? ReportedMessage,
    IReadOnlyList<AdminMessageDto> Context,
    IReadOnlyList<AdminUserWarningDto> ReportedUserWarnings,
    IReadOnlyList<AdminReportListItemDto> RelatedReports,
    AdminTeamListItemDto? Team,
    string? ReportedUserStatus,
    string Note);
