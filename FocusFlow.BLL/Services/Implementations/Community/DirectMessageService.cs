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
                lastMessage is null ? null : lastMessage.IsDeleted ? "This message was deleted." : lastMessage.Content,
                lastMessage?.SentAt,
                unread.TryGetValue(c.ConversationId, out var count) ? count : 0);
        }).ToList();
    }

    public async Task<IReadOnlyList<DirectMessageDto>> GetMessagesAsync(string userId, string peerId, int? beforeId, int limit, CancellationToken cancellationToken = default)
    {
        // A block stops new writes, it does not erase the thread. Both sides already received
        // these messages, so the history stays readable and the DM view can show the block state
        // (and the Unblock button) inside the conversation instead of dropping the user back to the list.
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

        if (await IsBlockedAsync(userId, peerId, cancellationToken))
        {
            throw new ForbiddenException("You cannot message this user.", "dm_blocked");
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

    public async Task<DirectMessageDto> EditAsync(string userId, string peerId, int messageId, EditDirectMessageRequest request, CancellationToken cancellationToken = default)
    {
        var message = await LoadMessageAsync(userId, peerId, messageId, cancellationToken);
        if (message.SenderId != userId)
        {
            throw new ForbiddenException("You can only edit your own messages.");
        }

        if (message.IsDeleted)
        {
            throw new ConflictException("This message was deleted.", "message_deleted");
        }

        var content = (request.Content ?? string.Empty).Trim();
        if (content.Length == 0 || content.Length > _options.MaxMessageLength)
        {
            throw new ValidationException($"Messages must be between 1 and {_options.MaxMessageLength} characters.", new { field = "content" });
        }

        message.Content = content;
        message.EditedAt = _clock.UtcNow;
        await _uow.SaveChangesAsync(cancellationToken);

        var recipientId = message.SenderId == peerId ? userId : peerId;
        var dto = CommunityMapper.ToDto(message, recipientId);
        await _notifier.NotifyDirectMessageUpdatedAsync(peerId, dto, cancellationToken);
        return dto;
    }

    public async Task DeleteAsync(string userId, string peerId, int messageId, CancellationToken cancellationToken = default)
    {
        var message = await LoadMessageAsync(userId, peerId, messageId, cancellationToken);
        if (message.SenderId != userId)
        {
            throw new ForbiddenException("You can only delete your own messages.");
        }

        if (message.IsDeleted)
        {
            return;
        }

        message.IsDeleted = true;
        message.ReadAt ??= _clock.UtcNow;
        await _uow.SaveChangesAsync(cancellationToken);

                var recipientId = message.SenderId == peerId ? userId : peerId;
        var dto = CommunityMapper.ToDto(message, recipientId);
        await _notifier.NotifyDirectMessageUpdatedAsync(peerId, dto, cancellationToken);
    }

    public async Task<DirectMessageDto> ToggleReactionAsync
(string userId, string peerId, int messageId, ToggleReactionRequest request, CancellationToken cancellationToken = default)
    {
        var message = await LoadMessageAsync(userId, peerId, messageId, cancellationToken);
        if (message.IsDeleted)
        {
            throw new NotFoundException("Message not found.");
        }

        var emoji = EmojiValidator.Validate(request.Emoji);
        var existing = message.Reactions.Where(r => r.UserId == userId && r.Emoji == emoji).ToList();
        if (existing.Count > 0)
        {
            // Remove every duplicate row, not just the first: a double submit used to leave two.
            foreach (var reaction in existing)
            {
                _uow.DirectMessageReactions.Remove(reaction);
                message.Reactions.Remove(reaction);
            }
        }
        else
        {
            if (message.Reactions.Select(r => r.Emoji).Distinct().Count() >= 20 &&
                message.Reactions.All(r => r.Emoji != emoji))
            {
                throw new ConflictException("This message has too many different reactions.", "reaction_limit");
            }

            var reaction = new DirectMessageReaction
            {
                DirectMessageId = messageId,
                UserId = userId,
                Emoji = emoji,
                CreatedAt = _clock.UtcNow
            };
            await _uow.DirectMessageReactions.AddAsync(reaction, cancellationToken);
            message.Reactions.Add(reaction);
        }

                await _uow.SaveChangesAsync(cancellationToken);
        var recipientId = message.SenderId == peerId ? userId : peerId;
        var dto = CommunityMapper.ToDto(message, recipientId);
        await _notifier.NotifyDirectMessageUpdatedAsync(peerId, dto, cancellationToken);
        return dto;
    }

    public async Task<IReadOnlyList<string>> GetBlockedUserIdsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var rows = await _uow.UserBlocks.FindAsync(b => b.UserId == userId, cancellationToken);
        return rows.Select(b => b.BlockedUserId).ToList();
    }

    public async Task<DirectMessageBlockStateDto> GetBlockStateAsync(string userId, string peerId, CancellationToken cancellationToken = default)
    {
        var blockedByMe = await _uow.UserBlocks.AnyAsync(
            b => b.UserId == userId && b.BlockedUserId == peerId, cancellationToken);
        var blockedMe = await _uow.UserBlocks.AnyAsync(
            b => b.UserId == peerId && b.BlockedUserId == userId, cancellationToken);
        return new DirectMessageBlockStateDto(blockedByMe, blockedMe);
    }

    public async Task BlockUserAsync(string userId, string peerId, CancellationToken cancellationToken = default)
    {
        if (userId == peerId)
        {
            throw new ValidationException("You cannot block yourself.");
        }

        var peer = await _uow.Users.GetByIdAsync(peerId, cancellationToken);
        if (peer is null || !peer.IsActive)
        {
            throw new NotFoundException("User not found.");
        }

        var existing = await _uow.UserBlocks.FirstOrDefaultAsync(
            b => b.UserId == userId && b.BlockedUserId == peerId, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        await _uow.UserBlocks.AddAsync(new UserBlock
        {
            UserId = userId,
            BlockedUserId = peerId,
            CreatedAt = _clock.UtcNow
        }, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyDirectMessagesChangedAsync(userId, cancellationToken);
        await _notifier.NotifyDirectMessagesChangedAsync(peerId, cancellationToken);
    }

    public async Task UnblockUserAsync(string userId, string peerId, CancellationToken cancellationToken = default)
    {
        var existing = await _uow.UserBlocks.FirstOrDefaultAsync(
            b => b.UserId == userId && b.BlockedUserId == peerId, cancellationToken);
        if (existing is null)
        {
            return;
        }

        _uow.UserBlocks.Remove(existing);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyDirectMessagesChangedAsync(userId, cancellationToken);
        await _notifier.NotifyDirectMessagesChangedAsync(peerId, cancellationToken);
    }

    public async Task MarkReadAsync
(string userId, string peerId, CancellationToken cancellationToken = default)
    {
        if (await IsBlockedAsync(userId, peerId, cancellationToken))
        {
            return;
        }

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

    private async Task<bool> IsBlockedAsync(string userA, string userB, CancellationToken cancellationToken)
        => await _uow.UserBlocks.AnyAsync(b =>
            (b.UserId == userA && b.BlockedUserId == userB) ||
            (b.UserId == userB && b.BlockedUserId == userA), cancellationToken);

    private async Task<DirectMessage> LoadMessageAsync(string userId, string peerId, int messageId, CancellationToken cancellationToken)
    {
        if (await IsBlockedAsync(userId, peerId, cancellationToken))
        {
            throw new NotFoundException("Message not found.");
        }

        var message = await _uow.DirectMessages.GetForUpdateAsync(messageId, cancellationToken)
            ?? throw new NotFoundException("Message not found.");

        var conversation = message.Conversation;
        var participant = conversation.UserLowId == userId && conversation.UserHighId == peerId
            || conversation.UserLowId == peerId && conversation.UserHighId == userId;
        if (!participant)
        {
            throw new NotFoundException("Message not found.");
        }

        return message;
    }
}
