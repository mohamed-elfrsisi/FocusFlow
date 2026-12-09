namespace FocusFlow.BLL.DTOs.Community;

public record FriendDto(int FriendshipId, string UserId, string Name, string? Nickname, string? AvatarUrl, bool IsOnline);
