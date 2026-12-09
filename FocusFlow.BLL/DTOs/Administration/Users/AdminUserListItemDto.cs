namespace FocusFlow.BLL.DTOs.Administration.Users;

public record AdminUserListItemDto(
    string UserId,
    string FullName,
    string Email,
    string Role,
    string AccountStatus,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    int TeamCount,
    int MessageCount,
    int ReportCount,
    int WarningCount,
    int StrikeCount);
