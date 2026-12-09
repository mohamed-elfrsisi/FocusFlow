namespace FocusFlow.DAL.Repositories.Implementations.Community;

public class ChannelMessageRepository : GenericRepository<ChannelMessage>, IChannelMessageRepository
{
    public ChannelMessageRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public async Task<List<ChannelMessage>> GetPageAsync(int channelId, int? threadId, int? beforeId, int limit, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking()
            .Include(m => m.Sender)
            .Include(m => m.Reactions)
            .Where(m => m.ChannelId == channelId && m.ThreadId == threadId);

        if (beforeId.HasValue)
        {
            query = query.Where(m => m.MessageId < beforeId.Value);
        }

        var page = await query.OrderByDescending(m => m.MessageId).Take(limit).ToListAsync(cancellationToken);
        page.Reverse();
        return page;
    }

    public Task<ChannelMessage?> GetWithDetailsAsync(int messageId, CancellationToken cancellationToken = default)
        => Set.Include(m => m.Sender)
            .Include(m => m.Channel)
            .Include(m => m.Reactions)
            .FirstOrDefaultAsync(m => m.MessageId == messageId, cancellationToken);

    public Task<int> CountByUserSinceAsync(string userId, DateTime sinceUtc, CancellationToken cancellationToken = default)
        => Set.CountAsync(m => m.SenderId == userId && m.CreatedAt >= sinceUtc, cancellationToken);

    public Task<int> CountDuplicatesSinceAsync(string userId, string content, DateTime sinceUtc, CancellationToken cancellationToken = default)
        => Set.CountAsync(m => m.SenderId == userId && m.CreatedAt >= sinceUtc && m.Content == content, cancellationToken);

    public async Task<Dictionary<int, int>> GetReplyCountsAsync(IReadOnlyCollection<int> threadIds, CancellationToken cancellationToken = default)
    {
        if (threadIds.Count == 0)
        {
            return new Dictionary<int, int>();
        }

        var rows = await Set.AsNoTracking()
            .Where(m => m.ThreadId != null && threadIds.Contains(m.ThreadId.Value) && !m.IsDeleted)
            .GroupBy(m => m.ThreadId!.Value)
            .Select(g => new { ThreadId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.ThreadId, r => r.Count);
    }
}
