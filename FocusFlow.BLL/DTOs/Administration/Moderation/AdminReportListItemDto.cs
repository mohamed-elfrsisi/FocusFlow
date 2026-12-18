namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminReportListItemDto(
    int ReportId,
    string TargetType,
    string Reason,
    string Status,
    string ReporterName,
    string? ReportedUserName,
    int? TeamId,
    string? TeamName,
    int? MessageId,
    int TargetId,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    string? AdminDecision);
