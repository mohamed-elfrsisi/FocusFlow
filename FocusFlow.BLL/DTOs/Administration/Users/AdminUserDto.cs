namespace FocusFlow.BLL.DTOs.Administration.Users;

// ---------------------------------------------------------------------------
// Users
// ---------------------------------------------------------------------------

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
