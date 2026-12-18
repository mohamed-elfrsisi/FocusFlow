namespace FocusFlow.BLL.DTOs.Community;

/// <summary>
/// One row of the people search on the friends surface.
/// <paramref name="Relationship"/> is none, requested (we sent it), incoming (they sent it)
/// or friends, so the row renders the right action without a second lookup.
/// <paramref name="FriendshipId"/> is set for a pending relationship, which is what
/// accepting an incoming request needs.
/// </summary>
public record UserSearchResultDto(
    string UserId,
    string Name,
    string? Nickname,
    string? AvatarUrl,
    bool IsOnline,
    string Relationship,
    int? FriendshipId);
