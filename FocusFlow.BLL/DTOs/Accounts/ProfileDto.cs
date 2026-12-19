namespace FocusFlow.BLL.DTOs.Accounts;

public record ProfileDto(
    string UserId,
    string FullName,
    string Email,
    string? ProfileImageUrl,
    bool EmailNotificationsEnabled,
    string? CoverUrl,
    string? Bio);
