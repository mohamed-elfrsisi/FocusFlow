namespace FocusFlow.BLL.Services.Implementations.Community;

public class CommunityCleanupService : ICommunityCleanupService
{
    private readonly IUnitOfWork _uow;

    public CommunityCleanupService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task PurgeUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        _uow.Friendships.RemoveRange(await _uow.Friendships.Query()
            .Where(f => f.RequesterId == userId || f.AddresseeId == userId)
            .ToListAsync(cancellationToken));

        var conversations = await _uow.DirectConversations.Query()
            .Where(c => c.UserLowId == userId || c.UserHighId == userId)
            .ToListAsync(cancellationToken);
        var conversationIds = conversations.Select(c => c.ConversationId).ToList();
        _uow.DirectMessages.RemoveRange(await _uow.DirectMessages.Query()
            .Where(m => conversationIds.Contains(m.ConversationId))
            .ToListAsync(cancellationToken));
        _uow.DirectConversations.RemoveRange(conversations);

        _uow.MessageReactions.RemoveRange(await _uow.MessageReactions.Query()
            .Where(r => r.UserId == userId)
            .ToListAsync(cancellationToken));
        _uow.SpamIncidents.RemoveRange(await _uow.SpamIncidents.Query()
            .Where(i => i.UserId == userId)
            .ToListAsync(cancellationToken));

        var ownMessages = await _uow.ChannelMessages.Query()
            .Where(m => m.SenderId == userId)
            .ToListAsync(cancellationToken);
        var ownMessageIds = ownMessages.Select(m => m.MessageId).ToList();

        // Threads the user started, or that hang off one of their messages, go away with their content.
        var threads = await _uow.ChannelThreads.Query()
            .Where(t => t.CreatedById == userId || ownMessageIds.Contains(t.RootMessageId))
            .ToListAsync(cancellationToken);
        var threadIds = threads.Select(t => t.ThreadId).ToList();
        var threadMessages = await _uow.ChannelMessages.Query()
            .Where(m => m.ThreadId != null && threadIds.Contains(m.ThreadId.Value))
            .ToListAsync(cancellationToken);

        var doomed = ownMessages.Concat(threadMessages).GroupBy(m => m.MessageId).Select(g => g.First()).ToList();
        _uow.ChannelMessages.RemoveRange(doomed);
        _uow.ChannelThreads.RemoveRange(threads);
        await _uow.SaveChangesAsync(cancellationToken);
    }
}
