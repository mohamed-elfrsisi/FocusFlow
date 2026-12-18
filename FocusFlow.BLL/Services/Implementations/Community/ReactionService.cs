namespace FocusFlow.BLL.Services.Implementations.Community;

public class ReactionService : IReactionService
{
    private const int MaxDistinctEmojiPerMessage = 20;

    private readonly IUnitOfWork _uow;
    private readonly ITeamAccessGuard _guard;
    private readonly IClock _clock;
    private readonly ICommunityNotifier _notifier;

    public ReactionService(IUnitOfWork uow, ITeamAccessGuard guard, IClock clock, ICommunityNotifier notifier)
    {
        _uow = uow;
        _guard = guard;
        _clock = clock;
        _notifier = notifier;
    }

    public async Task<ReactionChangedDto> ToggleAsync(string userId, int teamId, int messageId, ToggleReactionRequest request, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        var emoji = EmojiValidator.Validate(request.Emoji);

        var message = await _uow.ChannelMessages.GetWithDetailsAsync(messageId, cancellationToken);
        if (message is null || message.Channel.TeamId != teamId || message.IsDeleted)
        {
            throw new NotFoundException("Message not found.");
        }

        var existing = message.Reactions.Where(r => r.UserId == userId && r.Emoji == emoji).ToList();
        if (existing.Count > 0)
        {
            // Remove every duplicate row, not just the first: a double submit used to leave two.
            foreach (var reaction in existing)
            {
                _uow.MessageReactions.Remove(reaction);
                message.Reactions.Remove(reaction);
            }
        }
        else
        {
            if (message.Reactions.Select(r => r.Emoji).Distinct().Count() >= MaxDistinctEmojiPerMessage &&
                message.Reactions.All(r => r.Emoji != emoji))
            {
                throw new ConflictException("This message has too many different reactions.", "reaction_limit");
            }

            var reaction = new MessageReaction { MessageId = messageId, UserId = userId, Emoji = emoji, CreatedAt = _clock.UtcNow };
            await _uow.MessageReactions.AddAsync(reaction, cancellationToken);
            message.Reactions.Add(reaction);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        var change = new ReactionChangedDto(message.MessageId, message.ChannelId, message.ThreadId, CommunityMapper.ToReactions(message.Reactions));
        await _notifier.NotifyReactionsChangedAsync(teamId, change, cancellationToken);
        return change;
    }
}
