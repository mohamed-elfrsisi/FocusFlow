namespace FocusFlow.BLL.DTOs.Accounts;

/// <summary>
/// Editable profile fields. A null value leaves the field alone; an empty <c>Bio</c>
/// clears it, so the form can remove a bio as well as set one.
/// </summary>
public record UpdateProfileRequest(string? FullName, bool? EmailNotificationsEnabled, string? Bio);
