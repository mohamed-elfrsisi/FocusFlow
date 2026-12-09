namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IFriendService
{
    Task<FriendOverviewDto> GetOverviewAsync(string userId, CancellationToken cancellationToken = default);
    Task<FriendRequestDto> SendRequestAsync(string userId, SendFriendRequestRequest request, CancellationToken cancellationToken = default);
    Task AcceptAsync(string userId, int friendshipId, CancellationToken cancellationToken = default);
    Task DeclineAsync(string userId, int friendshipId, CancellationToken cancellationToken = default);
    Task RemoveAsync(string userId, int friendshipId, CancellationToken cancellationToken = default);
}
