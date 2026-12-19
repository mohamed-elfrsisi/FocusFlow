namespace FocusFlow.BLL.DTOs.Accounts;

/// <summary>
/// The profile card another user sees: identity, badges, bio, member-since date,
/// linked sign-in providers and the viewer's private note.
/// <para>
/// <c>Relationship</c> is <c>self</c>, <c>friends</c>, <c>requested</c> (the viewer asked),
/// <c>incoming</c> (this person asked) or <c>none</c>, so the card renders its buttons
/// without a second lookup. <c>FriendshipId</c> is set whenever a friendship row exists,
/// which is what accepting, cancelling or removing one needs.
/// </para>
/// </summary>
public record PublicProfileDto(
    string UserId,
    string FullName,
    string? Nickname,
    string? AvatarUrl,
    string? CoverUrl,
    string? Bio,
    DateTime MemberSince,
    string Role,
    bool IsVerified,
    bool IsOnline,
    string Relationship,
    int? FriendshipId,
    IReadOnlyList<string> Connections,
    string? Note);
