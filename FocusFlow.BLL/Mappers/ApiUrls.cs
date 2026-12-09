namespace FocusFlow.BLL.Mappers;

public static class ApiUrls
{
    public static string? Avatar(string userId, string? profileImage)
        => string.IsNullOrWhiteSpace(profileImage) ? null : $"/api/profile/picture/{userId}";
}
