namespace FocusFlow.BLL.ViewModels;

public record ProfileDto(string UserId, string FullName, string Email, string? ProfileImageUrl, bool EmailNotificationsEnabled);
public record UpdateProfileRequest(string? FullName, bool? EmailNotificationsEnabled);
public record DeleteAccountRequest(string Password);
