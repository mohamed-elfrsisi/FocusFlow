namespace FocusFlow.DAL.Repositories.Implementations.Community;

public class DirectMessageRepository : GenericRepository<DirectMessage>, IDirectMessageRepository
{
    public DirectMessageRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<DirectConversation?> GetConversationAsync(string userA, string userB, CancellationToken cancellationToken = default)
    {
        var low = string.CompareOrdinal(userA, userB) <= 0 ? userA : userB;
        var high = ReferenceEquals(low, userA) ? userB : userA;
        return Context.DirectConversations
            .FirstOrDefaultAsync(c => c.UserLowId == low && c.UserHighId == high, cancellationToken);
    }

    public Task<List<DirectConversation>> GetConversationsForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Context.DirectConversations.AsNoTracking()
            .Include(c => c.UserLow)
            .Include(c => c.UserHigh)
            .Where(c => c.UserLowId == userId || c.UserHighId == userId)
            .OrderByDescending(c => c.LastMessageAt)
            .Take(100)
            .ToListAsync(cancellationToken);

    public async Task<List<DirectMessage>> GetPageAsync(int conversationId, int? beforeId, int limit, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().Include(m => m.Sender).Include(m => m.Reactions)
            .Where(m => m.ConversationId == conversationId);
        if (beforeId.HasValue)
        {
            query = query.Where(m => m.DirectMessageId < beforeId.Value);
        }

        var page = await query.OrderByDescending(m => m.DirectMessageId).Take(limit).ToListAsync(cancellationToken);
        page.Reverse();
        return page;
    }

    public Task<DirectMessage?> GetWithDetailsAsync(int messageId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Include(m => m.Sender)
            .Include(m => m.Conversation)
            .Include(m => m.Reactions)
            .FirstOrDefaultAsync(m => m.DirectMessageId == messageId, cancellationToken);

    public Task<DirectMessage?> GetForUpdateAsync(int messageId, CancellationToken cancellationToken = default)
        => Set.Include(m => m.Sender)
            .Include(m => m.Conversation)
            .Include(m => m.Reactions)
            .FirstOrDefaultAsync(m => m.DirectMessageId == messageId, cancellationToken);

    public async Task<Dictionary<int, DirectMessage>> GetLastMessagesAsync(IReadOnlyCollection<int> conversationIds, CancellationToken cancellationToken = default)
    {
        if (conversationIds.Count == 0)
        {
            return new Dictionary<int, DirectMessage>();
        }

        var lastIds = await Set.AsNoTracking()
            .Where(m => conversationIds.Contains(m.ConversationId))
            .GroupBy(m => m.ConversationId)
            .Select(g => g.Max(m => m.DirectMessageId))
            .ToListAsync(cancellationToken);
        var messages = await Set.AsNoTracking().Where(m => lastIds.Contains(m.DirectMessageId)).ToListAsync(cancellationToken);
        return messages.ToDictionary(m => m.ConversationId);
    }

    public async Task<Dictionary<int, int>> GetUnreadCountsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var rows = await Set.AsNoTracking()
            .Where(m => m.SenderId != userId && m.ReadAt == null &&
                (m.Conversation.UserLowId == userId || m.Conversation.UserHighId == userId))
            .GroupBy(m => m.ConversationId)
            .Select(g => new { ConversationId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.ConversationId, r => r.Count);
    }

    public Task<List<DirectMessage>> GetUnreadFromPeerAsync(int conversationId, string readerId, CancellationToken cancellationToken = default)
        => Set.Where(m => m.ConversationId == conversationId && m.SenderId != readerId && m.ReadAt == null)
            .ToListAsync(cancellationToken);

    public Task<int> CountSentSinceAsync(string userId, DateTime sinceUtc, CancellationToken cancellationToken = default)
        => Set.CountAsync(m => m.SenderId == userId && m.SentAt >= sinceUtc, cancellationToken);

    public Task<bool> ShareTeamAsync(string userA, string userB, CancellationToken cancellationToken = default)
        => Context.TeamMembers.AnyAsync(m => m.UserId == userA &&
            Context.TeamMembers.Any(o => o.TeamId == m.TeamId && o.UserId == userB), cancellationToken);
}
