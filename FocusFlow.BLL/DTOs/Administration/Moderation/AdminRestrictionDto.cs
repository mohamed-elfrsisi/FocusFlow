namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminRestrictionDto(
    int UserRestrictionId,
    string UserId,
    string UserName,
    string UserEmail,
    string Type,
    string Reason,
    string? ReportReference,
    string IssuedBy,
    DateTime IssuedAt,
    DateTime? ExpiresAt,
    bool IsActive);
