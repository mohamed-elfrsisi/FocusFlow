namespace FocusFlow.BLL.Services.Implementations.Community;

public class DirectMessageService : IDirectMessageService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IPresenceTracker _presence;
    private readonly INicknameService _nicknames;
    private readonly INotificationService _notifications;
    private readonly ICommunityNotifier _notifier;
    private readonly CommunityOptions _options;

    public DirectMessageService(
        IUnitOfWork uow,
        IClock clock,
        IPresenceTracker presence,
        INicknameService nicknames,
        INotificationService notifications,
        ICommunityNotifier notifier,
        IOptions<CommunityOptions> options)
    {
        _uow = uow;
        _clock = clock;
        _presence = presence;
        _nicknames = nicknames;
        _notifications = notifications;
        _notifier = notifier;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<DirectConversationDto>> GetConversationsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var conversations = await _uow.DirectMessages.GetConversationsForUserAsync(userId, cancellationToken);
        var ids = conversations.Select(c => c.ConversationId).ToList();
        var last = await _uow.DirectMessages.GetLastMessagesAsync(ids, cancellationToken);
        var unread = await _uow.DirectMessages.GetUnreadCountsAsync(userId, cancellationToken);
        var peerIds = conversations.Select(c => c.UserLowId == userId ? c.UserHighId : c.UserLowId).ToList();
        var nicknames = await _nicknames.EnsureForUsersAsync(peerIds, cancellationToken);

        return conversations.Select(c =>
        {
            var peer = c.UserLowId == userId ? c.UserHigh : c.UserLow;
            last.TryGetValue(c.ConversationId, out var lastMessage);
            return new DirectConversationDto(
                c.ConversationId,
                peer.UserId,
                peer.FullName,
                nicknames.TryGetValue(peer.UserId, out var nick) ? nick : null,
                ApiUrls.Avatar(peer.UserId, peer.ProfileImage),
                _presence.IsOnline(peer.UserId),
                lastMessage?.Content,
                lastMessage?.SentAt,
                unread.TryGetValue(c.ConversationId, out var count) ? count : 0);
        }).ToList();
    }

    public async Task<IReadOnlyList<DirectMessageDto>> GetMessagesAsync(string userId, string peerId, int? beforeId, int limit, CancellationToken cancellationToken = default)
    {
        var conversation = await _uow.DirectMessages.GetConversationAsync(userId, peerId, cancellationToken);
        if (conversation is null)
        {
            return Array.Empty<DirectMessageDto>();
        }

        var page = await _uow.DirectMessages.GetPageAsync(conversation.ConversationId, beforeId, Math.Clamp(limit, 1, 100), cancellationToken);
        return page.Select(m => CommunityMapper.ToDto(m, m.SenderId == userId ? peerId : userId)).ToList();
    }

    public async Task<DirectMessageDto> SendAsync(string userId, string peerId, SendDirectMessageRequest request, CancellationToken cancellationToken = default)
    {
        if (userId == peerId)
        {
            throw new ValidationException("You cannot message yourself.");
        }

        var peer = await _uow.Users.GetByIdAsync(peerId, cancellationToken);
        if (peer is null || !peer.IsActive)
        {
            throw new NotFoundException("User not found.");
        }

        var sender = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                     ?? throw new NotFoundException("User not found.");

        var (content, attachmentUrl, attachmentName, attachmentKind) = InputValidator.Message(
            request.Content, request.AttachmentUrl, request.AttachmentName, request.AttachmentKind, _options.MaxMessageLength);

        var allowed = await _uow.Friendships.AreFriendsAsync(userId, peerId, cancellationToken)
                      || await _uow.DirectMessages.ShareTeamAsync(userId, peerId, cancellationToken);
        if (!allowed)
        {
            throw new ForbiddenException("You can only message friends or people who share a team with you.", "dm_not_allowed");
        }

        var now = _clock.UtcNow;
        var spam = _options.Spam;
        if (await _uow.DirectMessages.CountSentSinceAsync(userId, now.AddSeconds(-spam.WindowSeconds), cancellationToken) >= spam.MaxMessagesPerWindow)
        {
            throw new ConflictException("You are sending messages too fast. Slow down for a moment.", "spam_blocked");
        }

        var conversation = await _uow.DirectMessages.GetConversationAsync(userId, peerId, cancellationToken);
        if (conversation is null)
        {
            var userIsLow = string.CompareOrdinal(userId, peerId) <= 0;
            conversation = new DirectConversation
            {
                UserLowId = userIsLow ? userId : peerId,
                UserHighId = userIsLow ? peerId : userId,
                CreatedAt = now,
                LastMessageAt = now
            };
            await _uow.DirectConversations.AddAsync(conversation, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        var message = new DirectMessage
        {
            ConversationId = conversation.ConversationId,
            SenderId = userId,
            Content = content,
            AttachmentUrl = attachmentUrl,
            AttachmentName = attachmentName,
            AttachmentKind = attachmentKind,
            SentAt = now,
            Sender = sender
        };
        await _uow.DirectMessages.AddAsync(message, cancellationToken);
        conversation.LastMessageAt = now;
        await _uow.SaveChangesAsync(cancellationToken);

        var dto = CommunityMapper.ToDto(message, peerId);
        await _notifier.NotifyDirectMessageAsync(peerId, dto, cancellationToken);
        if (!_presence.IsOnline(peerId))
        {
            await _notifications.CreateAsync(peerId, "DirectMessage", $"New message from {sender.FullName}.", null, cancellationToken);
        }

        return dto;
    }

    public async Task MarkReadAsync(string userId, string peerId, CancellationToken cancellationToken = default)
    {
        var conversation = await _uow.DirectMessages.GetConversationAsync(userId, peerId, cancellationToken);
        if (conversation is null)
        {
            return;
        }

        var unread = await _uow.DirectMessages.GetUnreadFromPeerAsync(conversation.ConversationId, userId, cancellationToken);
        if (unread.Count == 0)
        {
            return;
        }

        var now = _clock.UtcNow;
        foreach (var message in unread)
        {
            message.ReadAt = now;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyDirectMessagesReadAsync(peerId, new DirectMessageReadDto(conversation.ConversationId, userId), cancellationToken);
    }
}
