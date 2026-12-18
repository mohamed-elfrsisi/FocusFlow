namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IFriendService
{
    Task<FriendOverviewDto> GetOverviewAsync(string userId, CancellationToken cancellationToken = default);
    Task<FriendRequestDto> SendRequestAsync(string userId, SendFriendRequestRequest request, CancellationToken cancellationToken = default);
    Task AcceptAsync(string userId, int friendshipId, CancellationToken cancellationToken = default);
    Task DeclineAsync(string userId, int friendshipId, CancellationToken cancellationToken = default);
    Task RemoveAsync(string userId, int friendshipId, CancellationToken cancellationToken = default);
    /// <summary>People search for the friends surface: name or nickname, minus self, friends and blocks.</summary>
    Task<IReadOnlyList<UserSearchResultDto>> SearchAsync(string userId, string? query, CancellationToken cancellationToken = default);
}
