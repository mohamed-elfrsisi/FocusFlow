namespace FocusFlow.BLL.ViewModels;

public record ProfileDto(int UserId, string FullName, string Email, string? ProfileImageUrl, bool EmailNotificationsEnabled);
public record UpdateProfileRequest(string? FullName, bool? EmailNotificationsEnabled);
public record DeleteAccountRequest(string Password);
