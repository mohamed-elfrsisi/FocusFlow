namespace FocusFlow.BLL.Mappers;

public static class ApiUrls
{
    public static string? Avatar(string userId, string? profileImage)
        => string.IsNullOrWhiteSpace(profileImage) ? null : $"/api/profile/picture/{userId}";

    public static string? Cover(string userId, string? coverImage)
        => string.IsNullOrWhiteSpace(coverImage) ? null : $"/api/profile/cover/{userId}";
}
