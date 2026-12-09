namespace FocusFlow.BLL.Services.Implementations.Community;

public class ThreadService : IThreadService
{
    private readonly IUnitOfWork _uow;
    private readonly ITeamAccessGuard _guard;
    private readonly IClock _clock;
    private readonly ICommunityNotifier _notifier;

    public ThreadService(IUnitOfWork uow, ITeamAccessGuard guard, IClock clock, ICommunityNotifier notifier)
    {
        _uow = uow;
        _guard = guard;
        _clock = clock;
        _notifier = notifier;
    }

    public async Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(string userId, int teamId, int channelId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        await RequireChannelAsync(teamId, channelId, cancellationToken);
        var threads = await _uow.Channels.GetThreadsAsync(channelId, cancellationToken);
        var counts = await _uow.ChannelMessages.GetReplyCountsAsync(threads.Select(t => t.ThreadId).ToList(), cancellationToken);
        return threads.Select(t => CommunityMapper.ToDto(t, counts.TryGetValue(t.ThreadId, out var c) ? c : 0)).ToList();
    }

    public async Task<ThreadDto> OpenThreadAsync(string userId, int teamId, int channelId, int messageId, OpenThreadRequest request, CancellationToken cancellationToken = default)
    {
        var member = await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        _guard.EnsureCanSpeak(member);
        await RequireChannelAsync(teamId, channelId, cancellationToken);

        var message = await _uow.ChannelMessages.GetWithDetailsAsync(messageId, cancellationToken);
        if (message is null || message.ChannelId != channelId || message.IsDeleted)
        {
            throw new NotFoundException("Message not found.");
        }

        if (message.ThreadId.HasValue)
        {
            throw new ConflictException("Threads cannot be started from inside another thread.", "nested_thread");
        }

        var existing = await _uow.Channels.GetThreadByRootAsync(messageId, cancellationToken);
        if (existing is not null)
        {
            return CommunityMapper.ToDto(existing, await CountRepliesAsync(existing.ThreadId, cancellationToken));
        }

        var title = string.IsNullOrWhiteSpace(request.Title)
            ? message.Content.Trim()
            : request.Title.Trim();
        title = title.Length > 100 ? title[..100] : title;
        if (title.Length == 0)
        {
            title = "Thread";
        }

        var now = _clock.UtcNow;
        var thread = new ChannelThread
        {
            ChannelId = channelId,
            RootMessageId = messageId,
            Title = title,
            CreatedById = userId,
            CreatedAt = now,
            LastActivityAt = now
        };
        await _uow.ChannelThreads.AddAsync(thread, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var created = await _uow.Channels.GetThreadAsync(channelId, thread.ThreadId, cancellationToken) ?? thread;
        var dto = CommunityMapper.ToDto(created, 0);
        await _notifier.NotifyThreadChangedAsync(teamId, dto, cancellationToken);
        return dto;
    }

    public async Task<ThreadDto> ArchiveThreadAsync(string userId, int teamId, int channelId, int threadId, CancellationToken cancellationToken = default)
    {
        var member = await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        await RequireChannelAsync(teamId, channelId, cancellationToken);
        var thread = await _uow.Channels.GetThreadAsync(channelId, threadId, cancellationToken)
            ?? throw new NotFoundException("Thread not found.");
        if (thread.CreatedById != userId && member.Role != TeamRole.Owner)
        {
            throw new ForbiddenException("Only the thread starter or the team owner can archive a thread.");
        }

        thread.IsArchived = true;
        await _uow.SaveChangesAsync(cancellationToken);
        var dto = CommunityMapper.ToDto(thread, await CountRepliesAsync(threadId, cancellationToken));
        await _notifier.NotifyThreadChangedAsync(teamId, dto, cancellationToken);
        return dto;
    }

    private async Task RequireChannelAsync(int teamId, int channelId, CancellationToken cancellationToken)
    {
        var channel = await _uow.Channels.GetChannelAsync(teamId, channelId, cancellationToken)
            ?? throw new NotFoundException("Channel not found.");
        if (channel.Type != ChannelType.Text)
        {
            throw new ValidationException("Threads only exist in text channels.", new { field = "channelId" });
        }
    }

    private async Task<int> CountRepliesAsync(int threadId, CancellationToken cancellationToken)
    {
        var counts = await _uow.ChannelMessages.GetReplyCountsAsync(new[] { threadId }, cancellationToken);
        return counts.TryGetValue(threadId, out var count) ? count : 0;
    }
}
