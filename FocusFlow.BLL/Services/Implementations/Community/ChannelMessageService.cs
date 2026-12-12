namespace FocusFlow.BLL.Services.Implementations.Community;

public class ChannelMessageService : IChannelMessageService
{
    private readonly IUnitOfWork _uow;
    private readonly ITeamAccessGuard _guard;
    private readonly ISpamGuard _spam;
    private readonly IClock _clock;
    private readonly ICommunityNotifier _notifier;
    private readonly INotificationService _notifications;
    private readonly CommunityOptions _options;
    private readonly ILogger<ChannelMessageService> _logger;

    public ChannelMessageService(
        IUnitOfWork uow,
        ITeamAccessGuard guard,
        ISpamGuard spam,
        IClock clock,
        ICommunityNotifier notifier,
        INotificationService notifications,
        IOptions<CommunityOptions> options,
        ILogger<ChannelMessageService> logger)
    {
        _uow = uow;
        _guard = guard;
        _spam = spam;
        _clock = clock;
        _notifier = notifier;
        _notifications = notifications;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ChannelMessageDto>> GetMessagesAsync(string userId, int teamId, int channelId, int? threadId, int? beforeId, int limit, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        await RequireTextChannelAsync(teamId, channelId, cancellationToken);
        if (threadId.HasValue)
        {
            _ = await _uow.Channels.GetThreadAsync(channelId, threadId.Value, cancellationToken)
                ?? throw new NotFoundException("Thread not found.");
        }

        var page = await _uow.ChannelMessages.GetPageAsync(channelId, threadId, beforeId, Math.Clamp(limit, 1, 100), cancellationToken);
        if (threadId.HasValue)
        {
            return page.Select(m => CommunityMapper.ToDto(m)).ToList();
        }

        var threads = await _uow.Channels.GetThreadsByRootIdsAsync(page.Select(m => m.MessageId).ToList(), cancellationToken);
        var byRoot = threads.ToDictionary(t => t.RootMessageId);
        var counts = await _uow.ChannelMessages.GetReplyCountsAsync(threads.Select(t => t.ThreadId).ToList(), cancellationToken);
        return page.Select(m =>
        {
            byRoot.TryGetValue(m.MessageId, out var thread);
            var replies = thread is not null && counts.TryGetValue(thread.ThreadId, out var count) ? count : 0;
            return CommunityMapper.ToDto(m, thread, replies);
        }).ToList();
    }

    public async Task<ChannelMessageDto> SendAsync(string userId, int teamId, int channelId, int? threadId, SendChannelMessageRequest request, CancellationToken cancellationToken = default)
    {
        var member = await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        _guard.EnsureCanSpeak(member);
        var channel = await RequireTextChannelAsync(teamId, channelId, cancellationToken);

        ChannelThread? thread = null;
        if (threadId.HasValue)
        {
            thread = await _uow.Channels.GetThreadAsync(channelId, threadId.Value, cancellationToken)
                ?? throw new NotFoundException("Thread not found.");
            if (thread.IsArchived)
            {
                throw new ConflictException("This thread is archived.", "thread_archived");
            }
        }

        var (content, attachmentUrl, attachmentName, attachmentKind) = InputValidator.Message(
            request.Content, request.AttachmentUrl, request.AttachmentName, request.AttachmentKind, _options.MaxMessageLength);

        if (content.Length > 0)
        {
            await _spam.InspectAsync(member, channelId, content, cancellationToken);
        }

        var now = _clock.UtcNow;
        var message = new ChannelMessage
        {
            ChannelId = channelId,
            ThreadId = threadId,
            SenderId = userId,
            Content = content,
            AttachmentUrl = attachmentUrl,
            AttachmentName = attachmentName,
            AttachmentKind = attachmentKind,
            CreatedAt = now
        };
        await _uow.ChannelMessages.AddAsync(message, cancellationToken);
        if (thread is not null)
        {
            thread.LastActivityAt = now;
        }

        await _uow.SaveChangesAsync(cancellationToken);

        var saved = await _uow.ChannelMessages.GetWithDetailsAsync(message.MessageId, cancellationToken) ?? message;
        var dto = CommunityMapper.ToDto(saved);
        await _notifier.NotifyMessageCreatedAsync(teamId, dto, cancellationToken);
        await NotifyRecipientsAsync(userId, dto.SenderName, teamId, channel, thread, content, cancellationToken);
        return dto;
    }

    public async Task<ChannelMessageDto> EditAsync(string userId, int teamId, int messageId, EditChannelMessageRequest request, CancellationToken cancellationToken = default)
    {
        var member = await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        _guard.EnsureCanSpeak(member);
        var message = await LoadMessageAsync(teamId, messageId, cancellationToken);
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

        var dto = CommunityMapper.ToDto(message);
        await _notifier.NotifyMessageUpdatedAsync(teamId, dto, cancellationToken);
        return dto;
    }

    public async Task DeleteAsync(string userId, int teamId, int messageId, CancellationToken cancellationToken = default)
    {
        var member = await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        var message = await LoadMessageAsync(teamId, messageId, cancellationToken);
        if (message.SenderId != userId && member.Role != TeamRole.Owner)
        {
            throw new ForbiddenException("Only the author or the team owner can delete a message.");
        }

        if (message.IsDeleted)
        {
            return;
        }

        // Soft delete keeps the text available for moderation review.
        message.IsDeleted = true;
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyMessageDeletedAsync(teamId, new MessageDeletedDto(message.ChannelId, message.ThreadId, message.MessageId), cancellationToken);
    }

    private async Task<TeamChannel> RequireTextChannelAsync(int teamId, int channelId, CancellationToken cancellationToken)
    {
        var channel = await _uow.Channels.GetChannelAsync(teamId, channelId, cancellationToken)
            ?? throw new NotFoundException("Channel not found.");
        if (channel.Type != ChannelType.Text)
        {
            throw new ValidationException("Voice channels do not have text chat.", new { field = "channelId" });
        }

        return channel;
    }

    private async Task<ChannelMessage> LoadMessageAsync(int teamId, int messageId, CancellationToken cancellationToken)
    {
        var message = await _uow.ChannelMessages.GetWithDetailsAsync(messageId, cancellationToken);
        if (message is null || message.Channel.TeamId != teamId)
        {
            throw new NotFoundException("Message not found.");
        }

        return message;
    }

    /// <summary>Mentions and thread replies create notifications. A failure here must never fail the send.</summary>
    private async Task NotifyRecipientsAsync(string senderId, string senderName, int teamId, TeamChannel channel, ChannelThread? thread, string content, CancellationToken cancellationToken)
    {
        try
        {
            var notified = new HashSet<string> { senderId };
            var names = MentionParser.ExtractNicknames(content).Select(n => n.ToLowerInvariant()).ToList();
            if (names.Count > 0)
            {
                var candidates = await _uow.Users.Query().AsNoTracking()
                    .Where(u => u.IsActive && u.Nickname != null && names.Contains(u.Nickname.ToLower()))
                    .Select(u => u.UserId)
                    .ToListAsync(cancellationToken);
                var members = await _uow.TeamMembers.Query().AsNoTracking()
                    .Where(m => m.TeamId == teamId && candidates.Contains(m.UserId))
                    .Select(m => m.UserId)
                    .ToListAsync(cancellationToken);
                foreach (var id in members.Where(notified.Add))
                {
                    await _notifications.CreateAsync(id, "Mention", $"{senderName} mentioned you in #{channel.Name}", teamId, cancellationToken);
                }
            }

            if (thread is not null && notified.Add(thread.CreatedById))
            {
                await _notifications.CreateAsync(thread.CreatedById, "ThreadReply", $"{senderName} replied in your thread \"{thread.Title}\"", teamId, cancellationToken);
            }
        }
        catch (System.Exception ex)
        {
            _logger.LogWarning(ex, "Could not create chat notifications for team {TeamId}.", teamId);
        }
    }
}
