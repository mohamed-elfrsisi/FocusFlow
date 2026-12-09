namespace FocusFlow.DAL.Repositories.Abstractions.Community;

public interface IChannelRepository : IGenericRepository<TeamChannel>
{
    Task<List<ChannelCategory>> GetCategoriesAsync(int teamId, CancellationToken cancellationToken = default);
    Task<ChannelCategory?> GetCategoryAsync(int teamId, int categoryId, CancellationToken cancellationToken = default);
    Task<List<TeamChannel>> GetChannelsAsync(int teamId, CancellationToken cancellationToken = default);
    Task<TeamChannel?> GetChannelAsync(int teamId, int channelId, CancellationToken cancellationToken = default);
    Task<int> NextCategoryPositionAsync(int teamId, CancellationToken cancellationToken = default);
    Task<int> NextChannelPositionAsync(int teamId, int? categoryId, CancellationToken cancellationToken = default);
    Task<List<ChannelThread>> GetThreadsAsync(int channelId, CancellationToken cancellationToken = default);
    Task<ChannelThread?> GetThreadAsync(int channelId, int threadId, CancellationToken cancellationToken = default);
    Task<ChannelThread?> GetThreadByRootAsync(int rootMessageId, CancellationToken cancellationToken = default);
    Task<List<ChannelThread>> GetThreadsByRootIdsAsync(IReadOnlyCollection<int> rootMessageIds, CancellationToken cancellationToken = default);
}
