namespace FocusFlow.BLL.Mappers;

public static class ProfileMapper
{
    public static ProfileDto ToDto(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        ApiUrls.Avatar(user.UserId, user.ProfileImage),
        user.EmailNotificationsEnabled,
        ApiUrls.Cover(user.UserId, user.CoverImage),
        user.Bio);

    public static UserDto ToUserDto(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        ApiUrls.Avatar(user.UserId, user.ProfileImage),
        user.EmailVerified,
        user.Role.ToString());

    public static AdminUserDto ToAdminUserDto(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        ApiUrls.Avatar(user.UserId, user.ProfileImage),
        user.Role.ToString(),
        user.IsActive,
        user.EmailVerified,
        user.CreatedAt,
        user.LastLoginAt,
        user.LastActiveAt);
}
