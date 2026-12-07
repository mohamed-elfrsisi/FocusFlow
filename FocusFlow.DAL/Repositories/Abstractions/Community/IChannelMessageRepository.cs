namespace FocusFlow.DAL.Repositories.Abstractions.Community;

public interface IChannelMessageRepository : IGenericRepository<ChannelMessage>
{
    /// <summary>Returns one page of messages, oldest first. A null threadId means the channel's main timeline.</summary>
    Task<List<ChannelMessage>> GetPageAsync(int channelId, int? threadId, int? beforeId, int limit, CancellationToken cancellationToken = default);
    Task<ChannelMessage?> GetWithDetailsAsync(int messageId, CancellationToken cancellationToken = default);
    Task<int> CountByUserSinceAsync(string userId, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<int> CountDuplicatesSinceAsync(string userId, string content, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<Dictionary<int, int>> GetReplyCountsAsync(IReadOnlyCollection<int> threadIds, CancellationToken cancellationToken = default);
}
