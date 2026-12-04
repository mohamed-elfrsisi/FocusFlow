namespace FocusFlow.BLL.ViewModels;

public record AdminUserDto(
    string UserId,
    string FullName,
    string Email,
    string? ProfileImageUrl,
    string Role,
    bool IsActive,
    bool EmailVerified,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    DateTime? LastActiveAt);

public record AdminOverviewDto(int TotalUsers, int ActiveUsers, int AdminUsers, int NewUsersLast30Days, int AuditEvents);
public record AdminAuditLogDto(int AuditLogId, string AdminEmail, string Action, string TargetType, string? TargetId, string? Details, DateTime CreatedAt);
