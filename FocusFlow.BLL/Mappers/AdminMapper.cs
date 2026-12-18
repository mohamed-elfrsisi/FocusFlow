namespace FocusFlow.BLL.Mappers;

public static class AdminMapper
{
    public static AdminAuditLogDto ToAuditDto(AuditLog log) => new(
        log.AuditLogId,
        log.AdminEmail,
        log.Action,
        log.TargetType,
        log.TargetId,
        log.Details,
        log.CreatedAt);

    public static AdminReportListItemDto ToReportDto(
        Report report,
        string reporterName,
        string? reportedUserName,
        string? teamName) => new(
        report.ReportId,
        report.TargetType.ToString(),
        report.Reason,
        report.Status.ToString(),
        reporterName,
        reportedUserName,
        report.TeamId,
        teamName,
        report.MessageId,
        report.TargetId,
        report.CreatedAt,
        report.ReviewedAt,
        report.AdminDecision);

    public static AdminWarningDto ToWarningDto(UserWarning warning, string userName, string userEmail, string issuedBy) => new(
        warning.UserWarningId,
        warning.UserId,
        userName,
        userEmail,
        warning.WarningNumber,
        warning.ViolationType.ToString(),
        warning.IsStrike,
        warning.Reason,
        warning.Status.ToString(),
        issuedBy,
        warning.IssuedAt);

    public static AdminUserWarningDto ToUserWarningDto(UserWarning warning, string issuedBy) => new(
        warning.UserWarningId,
        warning.WarningNumber,
        warning.ViolationType.ToString(),
        warning.IsStrike,
        warning.Reason,
        warning.Status.ToString(),
        issuedBy,
        warning.IssuedAt,
        warning.EvidenceReference);
}
