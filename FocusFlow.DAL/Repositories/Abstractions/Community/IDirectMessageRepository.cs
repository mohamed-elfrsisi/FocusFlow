namespace FocusFlow.DAL.Repositories.Abstractions.Community;

public interface IDirectMessageRepository : IGenericRepository<DirectMessage>
{
    Task<DirectConversation?> GetConversationAsync(string userA, string userB, CancellationToken cancellationToken = default);
    Task<List<DirectConversation>> GetConversationsForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<List<DirectMessage>> GetPageAsync(int conversationId, int? beforeId, int limit, CancellationToken cancellationToken = default);
    Task<DirectMessage?> GetWithDetailsAsync(int messageId, CancellationToken cancellationToken = default);
    Task<DirectMessage?> GetForUpdateAsync(int messageId, CancellationToken cancellationToken = default);
    Task<Dictionary<int, DirectMessage>> GetLastMessagesAsync(IReadOnlyCollection<int> conversationIds, CancellationToken cancellationToken = default);
    Task<Dictionary<int, int>> GetUnreadCountsAsync(string userId, CancellationToken cancellationToken = default);
    Task<List<DirectMessage>> GetUnreadFromPeerAsync(int conversationId, string readerId, CancellationToken cancellationToken = default);
    Task<int> CountSentSinceAsync(string userId, DateTime sinceUtc, CancellationToken cancellationToken = default);
    Task<bool> ShareTeamAsync(string userA, string userB, CancellationToken cancellationToken = default);
}
