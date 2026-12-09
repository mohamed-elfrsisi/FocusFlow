namespace FocusFlow.BLL.Services.Implementations.Community;

public class FriendService : IFriendService
{
    private const int MaxOutgoingPending = 50;

    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IPresenceTracker _presence;
    private readonly INicknameService _nicknames;
    private readonly INotificationService _notifications;
    private readonly ICommunityNotifier _notifier;

    public FriendService(
        IUnitOfWork uow,
        IClock clock,
        IPresenceTracker presence,
        INicknameService nicknames,
        INotificationService notifications,
        ICommunityNotifier notifier)
    {
        _uow = uow;
        _clock = clock;
        _presence = presence;
        _nicknames = nicknames;
        _notifications = notifications;
        _notifier = notifier;
    }

    public async Task<FriendOverviewDto> GetOverviewAsync(string userId, CancellationToken cancellationToken = default)
    {
        var rows = await _uow.Friendships.GetForUserAsync(userId, cancellationToken);
        var otherIds = rows.Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId).ToList();
        var nicknames = await _nicknames.EnsureForUsersAsync(otherIds, cancellationToken);

        string? Nick(string id) => nicknames.TryGetValue(id, out var n) ? n : null;

        var friends = new List<FriendDto>();
        var requests = new List<FriendRequestDto>();
        foreach (var row in rows)
        {
            var incoming = row.AddresseeId == userId;
            var other = incoming ? row.Requester : row.Addressee;
            if (row.Status == FriendshipStatus.Accepted)
            {
                friends.Add(new FriendDto(row.FriendshipId, other.UserId, other.FullName, Nick(other.UserId),
                    ApiUrls.Avatar(other.UserId, other.ProfileImage), _presence.IsOnline(other.UserId)));
            }
            else if (row.Status == FriendshipStatus.Pending)
            {
                requests.Add(new FriendRequestDto(row.FriendshipId, other.UserId, other.FullName, Nick(other.UserId),
                    ApiUrls.Avatar(other.UserId, other.ProfileImage), row.CreatedAt, incoming));
            }
        }

        return new FriendOverviewDto(
            friends.OrderByDescending(f => f.IsOnline).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            requests);
    }

    public async Task<FriendRequestDto> SendRequestAsync(string userId, SendFriendRequestRequest request, CancellationToken cancellationToken = default)
    {
        var identifier = (request.Identifier ?? string.Empty).Trim().TrimStart('@');
        if (identifier.Length == 0 || identifier.Length > 450)
        {
            throw new ValidationException("Enter a nickname or user id.", new { field = "identifier" });
        }

        var lowered = identifier.ToLower();
        var target = await _uow.Users.FirstOrDefaultAsync(
                         u => u.IsActive && (u.UserId == identifier || (u.Nickname != null && u.Nickname.ToLower() == lowered)),
                         cancellationToken)
                     ?? throw new NotFoundException("No user found with that nickname or id.");
        if (target.UserId == userId)
        {
            throw new ValidationException("You cannot add yourself as a friend.", new { field = "identifier" });
        }

        var me = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                 ?? throw new NotFoundException("User not found.");
        var existing = await _uow.Friendships.FindBetweenAsync(userId, target.UserId, cancellationToken);
        var now = _clock.UtcNow;

        if (existing is not null)
        {
            if (existing.Status == FriendshipStatus.Accepted)
            {
                throw new ConflictException("You are already friends.", "already_friends");
            }

            if (existing.Status == FriendshipStatus.Pending)
            {
                if (existing.RequesterId == userId)
                {
                    throw new ConflictException("You already sent this person a request.", "request_pending");
                }

                // They already asked us: sending a request back accepts theirs.
                existing.Status = FriendshipStatus.Accepted;
                existing.RespondedAt = now;
                await _uow.SaveChangesAsync(cancellationToken);
                await AfterAcceptAsync(me, target.UserId, cancellationToken);
                return ToRequestDto(existing, target, false);
            }

            // Declined earlier: allow a fresh request from the current user.
            existing.RequesterId = userId;
            existing.AddresseeId = target.UserId;
            existing.Status = FriendshipStatus.Pending;
            existing.CreatedAt = now;
            existing.RespondedAt = null;
        }
        else
        {
            if (await _uow.Friendships.CountAsync(f => f.RequesterId == userId && f.Status == FriendshipStatus.Pending, cancellationToken) >= MaxOutgoingPending)
            {
                throw new ConflictException("You have too many pending friend requests.", "request_limit");
            }

            existing = new Friendship
            {
                RequesterId = userId,
                AddresseeId = target.UserId,
                Status = FriendshipStatus.Pending,
                CreatedAt = now
            };
            await _uow.Friendships.AddAsync(existing, cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        await _notifications.CreateAsync(target.UserId, "FriendRequest", $"{me.FullName} sent you a friend request.", null, cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(target.UserId, cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(userId, cancellationToken);
        return ToRequestDto(existing, target, false);
    }

    public async Task AcceptAsync(string userId, int friendshipId, CancellationToken cancellationToken = default)
    {
        var friendship = await _uow.Friendships.GetWithUsersAsync(friendshipId, cancellationToken)
                         ?? throw new NotFoundException("Friend request not found.");
        if (friendship.AddresseeId != userId || friendship.Status != FriendshipStatus.Pending)
        {
            throw new ForbiddenException("You cannot accept this request.");
        }

        friendship.Status = FriendshipStatus.Accepted;
        friendship.RespondedAt = _clock.UtcNow;
        await _uow.SaveChangesAsync(cancellationToken);
        await AfterAcceptAsync(friendship.Addressee, friendship.RequesterId, cancellationToken);
    }

    public async Task DeclineAsync(string userId, int friendshipId, CancellationToken cancellationToken = default)
    {
        var friendship = await _uow.Friendships.GetByIdAsync(friendshipId, cancellationToken)
                         ?? throw new NotFoundException("Friend request not found.");
        if (friendship.AddresseeId != userId || friendship.Status != FriendshipStatus.Pending)
        {
            throw new ForbiddenException("You cannot decline this request.");
        }

        friendship.Status = FriendshipStatus.Declined;
        friendship.RespondedAt = _clock.UtcNow;
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(friendship.RequesterId, cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(userId, cancellationToken);
    }

    public async Task RemoveAsync(string userId, int friendshipId, CancellationToken cancellationToken = default)
    {
        var friendship = await _uow.Friendships.GetByIdAsync(friendshipId, cancellationToken)
                         ?? throw new NotFoundException("Friendship not found.");
        if (friendship.RequesterId != userId && friendship.AddresseeId != userId)
        {
            throw new ForbiddenException();
        }

        var other = friendship.RequesterId == userId ? friendship.AddresseeId : friendship.RequesterId;
        _uow.Friendships.Remove(friendship);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(other, cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(userId, cancellationToken);
    }

    private async Task AfterAcceptAsync(User accepter, string otherUserId, CancellationToken cancellationToken)
    {
        await _notifications.CreateAsync(otherUserId, "FriendAccepted", $"{accepter.FullName} accepted your friend request.", null, cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(otherUserId, cancellationToken);
        await _notifier.NotifyFriendsChangedAsync(accepter.UserId, cancellationToken);
    }

    private static FriendRequestDto ToRequestDto(Friendship friendship, User other, bool incoming) => new(
        friendship.FriendshipId, other.UserId, other.FullName, other.Nickname,
        ApiUrls.Avatar(other.UserId, other.ProfileImage), friendship.CreatedAt, incoming);
}
