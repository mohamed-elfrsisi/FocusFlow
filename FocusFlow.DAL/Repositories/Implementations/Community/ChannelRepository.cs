namespace FocusFlow.DAL.Repositories.Implementations.Community;

public class ChannelRepository : GenericRepository<TeamChannel>, IChannelRepository
{
    public ChannelRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<ChannelCategory>> GetCategoriesAsync(int teamId, CancellationToken cancellationToken = default)
        => Context.ChannelCategories.AsNoTracking()
            .Where(c => c.TeamId == teamId)
            .OrderBy(c => c.Position).ThenBy(c => c.CategoryId)
            .ToListAsync(cancellationToken);

    public Task<ChannelCategory?> GetCategoryAsync(int teamId, int categoryId, CancellationToken cancellationToken = default)
        => Context.ChannelCategories.FirstOrDefaultAsync(c => c.TeamId == teamId && c.CategoryId == categoryId, cancellationToken);

    public Task<List<TeamChannel>> GetChannelsAsync(int teamId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Where(c => c.TeamId == teamId)
            .OrderBy(c => c.Position).ThenBy(c => c.ChannelId)
            .ToListAsync(cancellationToken);

    public Task<TeamChannel?> GetChannelAsync(int teamId, int channelId, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(c => c.TeamId == teamId && c.ChannelId == channelId, cancellationToken);

    public async Task<int> NextCategoryPositionAsync(int teamId, CancellationToken cancellationToken = default)
    {
        var max = await Context.ChannelCategories.Where(c => c.TeamId == teamId)
            .MaxAsync(c => (int?)c.Position, cancellationToken);
        return (max ?? -1) + 1;
    }

    public async Task<int> NextChannelPositionAsync(int teamId, int? categoryId, CancellationToken cancellationToken = default)
    {
        var max = await Set.Where(c => c.TeamId == teamId && c.CategoryId == categoryId)
            .MaxAsync(c => (int?)c.Position, cancellationToken);
        return (max ?? -1) + 1;
    }

    public Task<List<ChannelThread>> GetThreadsAsync(int channelId, CancellationToken cancellationToken = default)
        => Context.ChannelThreads.AsNoTracking()
            .Include(t => t.CreatedBy)
            .Where(t => t.ChannelId == channelId)
            .OrderByDescending(t => t.LastActivityAt)
            .Take(100)
            .ToListAsync(cancellationToken);

    public Task<ChannelThread?> GetThreadAsync(int channelId, int threadId, CancellationToken cancellationToken = default)
        => Context.ChannelThreads.Include(t => t.CreatedBy)
            .FirstOrDefaultAsync(t => t.ChannelId == channelId && t.ThreadId == threadId, cancellationToken);

    public Task<ChannelThread?> GetThreadByRootAsync(int rootMessageId, CancellationToken cancellationToken = default)
        => Context.ChannelThreads.Include(t => t.CreatedBy)
            .FirstOrDefaultAsync(t => t.RootMessageId == rootMessageId, cancellationToken);

    public Task<List<ChannelThread>> GetThreadsByRootIdsAsync(IReadOnlyCollection<int> rootMessageIds, CancellationToken cancellationToken = default)
        => Context.ChannelThreads.AsNoTracking()
            .Where(t => rootMessageIds.Contains(t.RootMessageId))
            .ToListAsync(cancellationToken);
}
