namespace FocusFlow.BLL.DTOs.Accounts;

public record UserDto(string UserId, string FullName, string Email, string? ProfileImageUrl, bool EmailVerified, string Role);
