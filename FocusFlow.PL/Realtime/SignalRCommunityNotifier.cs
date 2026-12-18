namespace FocusFlow.PL.Realtime;

public class SignalRCommunityNotifier : ICommunityNotifier
{
    private readonly IHubContext<CommunityHub> _hub;

    public SignalRCommunityNotifier(IHubContext<CommunityHub> hub)
    {
        _hub = hub;
    }

    public Task NotifyLayoutChangedAsync(int teamId, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("LayoutChanged", new { teamId }, cancellationToken);

    public Task NotifyMessageCreatedAsync(int teamId, ChannelMessageDto message, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("MessageCreated", new { teamId, message }, cancellationToken);

    public Task NotifyMessageUpdatedAsync(int teamId, ChannelMessageDto message, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("MessageUpdated", new { teamId, message }, cancellationToken);

    public Task NotifyMessageDeletedAsync(int teamId, MessageDeletedDto deleted, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("MessageDeleted", new { teamId, deleted }, cancellationToken);

    public Task NotifyReactionsChangedAsync(int teamId, ReactionChangedDto change, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("ReactionsChanged", new { teamId, change }, cancellationToken);

    public Task NotifyThreadChangedAsync(int teamId, ThreadDto thread, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("ThreadChanged", new { teamId, thread }, cancellationToken);

    public Task NotifyMemberMuteChangedAsync(int teamId, string userId, DateTime? mutedUntil, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.Team(teamId)).SendAsync("MemberMuteChanged", new { teamId, userId, mutedUntil }, cancellationToken);

    public Task NotifyFriendsChangedAsync(string userId, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.User(userId)).SendAsync("FriendsChanged", cancellationToken);

    public Task NotifyDirectMessageAsync(string recipientId, DirectMessageDto message, CancellationToken cancellationToken = default)
        => _hub.Clients.Groups(new[] { CommunityGroups.User(recipientId), CommunityGroups.User(message.SenderId) })
            .SendAsync("DirectMessageReceived", message, cancellationToken);

    public Task NotifyDirectMessageUpdatedAsync(string peerId, DirectMessageDto message, CancellationToken cancellationToken = default)
        => _hub.Clients.Groups(new[] { CommunityGroups.User(message.RecipientId), CommunityGroups.User(message.SenderId) })
            .SendAsync("DirectMessageUpdated", message, cancellationToken);

    public Task NotifyDirectMessagesReadAsync(string peerId, DirectMessageReadDto read, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.User(peerId)).SendAsync("DirectMessagesRead", read, cancellationToken);

    public Task NotifyDirectMessagesChangedAsync(string userId, CancellationToken cancellationToken = default)
        => _hub.Clients.Group(CommunityGroups.User(userId)).SendAsync("DirectMessagesChanged", cancellationToken);
}
