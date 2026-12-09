namespace FocusFlow.DAL.Repositories.Implementations.Community;

public class FriendshipRepository : GenericRepository<Friendship>, IFriendshipRepository
{
    public FriendshipRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<Friendship?> FindBetweenAsync(string userA, string userB, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(f =>
            (f.RequesterId == userA && f.AddresseeId == userB) ||
            (f.RequesterId == userB && f.AddresseeId == userA), cancellationToken);

    public Task<List<Friendship>> GetForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Include(f => f.Requester)
            .Include(f => f.Addressee)
            .Where(f => (f.RequesterId == userId || f.AddresseeId == userId) && f.Status != FriendshipStatus.Declined)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Friendship?> GetWithUsersAsync(int friendshipId, CancellationToken cancellationToken = default)
        => Set.Include(f => f.Requester)
            .Include(f => f.Addressee)
            .FirstOrDefaultAsync(f => f.FriendshipId == friendshipId, cancellationToken);

    public Task<bool> AreFriendsAsync(string userA, string userB, CancellationToken cancellationToken = default)
        => Set.AnyAsync(f => f.Status == FriendshipStatus.Accepted &&
            ((f.RequesterId == userA && f.AddresseeId == userB) ||
             (f.RequesterId == userB && f.AddresseeId == userA)), cancellationToken);
}
