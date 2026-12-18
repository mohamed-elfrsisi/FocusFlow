namespace FocusFlow.BLL.Services.Abstractions.Community;

/// <summary>Pushes community events to connected clients. Implemented in the presentation layer with SignalR.</summary>
public interface ICommunityNotifier
{
    Task NotifyLayoutChangedAsync(int teamId, CancellationToken cancellationToken = default);
    Task NotifyMessageCreatedAsync(int teamId, ChannelMessageDto message, CancellationToken cancellationToken = default);
    Task NotifyMessageUpdatedAsync(int teamId, ChannelMessageDto message, CancellationToken cancellationToken = default);
    Task NotifyMessageDeletedAsync(int teamId, MessageDeletedDto deleted, CancellationToken cancellationToken = default);
    Task NotifyReactionsChangedAsync(int teamId, ReactionChangedDto change, CancellationToken cancellationToken = default);
    Task NotifyThreadChangedAsync(int teamId, ThreadDto thread, CancellationToken cancellationToken = default);
    Task NotifyMemberMuteChangedAsync(int teamId, string userId, DateTime? mutedUntil, CancellationToken cancellationToken = default);
    Task NotifyFriendsChangedAsync(string userId, CancellationToken cancellationToken = default);
    Task NotifyDirectMessageAsync(string recipientId, DirectMessageDto message, CancellationToken cancellationToken = default);
    Task NotifyDirectMessageUpdatedAsync(string peerId, DirectMessageDto message, CancellationToken cancellationToken = default);
    Task NotifyDirectMessagesReadAsync(string peerId, DirectMessageReadDto read, CancellationToken cancellationToken = default);
    Task NotifyDirectMessagesChangedAsync(string userId, CancellationToken cancellationToken = default);
}
