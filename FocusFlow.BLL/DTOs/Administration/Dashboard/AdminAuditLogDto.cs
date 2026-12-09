namespace FocusFlow.BLL.DTOs.Administration.Dashboard;

public record AdminAuditLogDto(
    int AuditLogId,
    string AdminEmail,
    string Action,
    string TargetType,
    string? TargetId,
    string? Details,
    DateTime CreatedAt);
