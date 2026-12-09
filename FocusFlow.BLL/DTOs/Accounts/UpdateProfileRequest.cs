namespace FocusFlow.BLL.DTOs.Accounts;

public record UpdateProfileRequest(string? FullName, bool? EmailNotificationsEnabled);
