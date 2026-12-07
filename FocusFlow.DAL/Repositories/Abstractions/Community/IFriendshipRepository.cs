namespace FocusFlow.DAL.Repositories.Abstractions.Community;

public interface IFriendshipRepository : IGenericRepository<Friendship>
{
    /// <summary>Finds the relationship between two users regardless of who sent the request.</summary>
    Task<Friendship?> FindBetweenAsync(string userA, string userB, CancellationToken cancellationToken = default);
    Task<List<Friendship>> GetForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<Friendship?> GetWithUsersAsync(int friendshipId, CancellationToken cancellationToken = default);
    Task<bool> AreFriendsAsync(string userA, string userB, CancellationToken cancellationToken = default);
}
