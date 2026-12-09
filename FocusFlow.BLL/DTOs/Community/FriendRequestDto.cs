namespace FocusFlow.BLL.DTOs.Community;

public record FriendRequestDto(int FriendshipId, string UserId, string Name, string? Nickname, string? AvatarUrl, DateTime CreatedAt, bool Incoming);
