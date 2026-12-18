using System.Text.RegularExpressions;

namespace FocusFlow.BLL.Services.Implementations.Community;

public class SpamGuard : ISpamGuard
{
    private static readonly Regex LinkPattern = new(@"https?://|www\.", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly SpamOptions _options;
    private readonly INotificationService _notifications;
    private readonly ICommunityNotifier _notifier;

    public SpamGuard(
        IUnitOfWork uow,
        IClock clock,
        IOptions<CommunityOptions> options,
        INotificationService notifications,
        ICommunityNotifier notifier)
    {
        _uow = uow;
        _clock = clock;
        _options = options.Value.Spam;
        _notifications = notifications;
        _notifier = notifier;
    }

    public async Task InspectAsync(TeamMember member, int channelId, string content, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var reason = await DetectAsync(member.UserId, content, now, cancellationToken);
        if (reason is null)
        {
            return;
        }

        var sample = content.Length > 200 ? content[..200] : content;
        var strikeSince = now.AddMinutes(-_options.StrikeWindowMinutes);

        // A rejected message is never delivered, so the usual next step is to press send again on the same
        // text. That retry is the same attempt, not a new strike: without this, one message pressed three
        // times mutes its author for the whole mute window.
        var repeated = await _uow.SpamIncidents.AnyAsync(
            i => i.TeamId == member.TeamId && i.UserId == member.UserId && i.CreatedAt >= strikeSince
                 && i.Reason == reason.Value && i.ContentSample == sample,
            cancellationToken);
        if (repeated)
        {
            throw new ConflictException(Describe(reason.Value), "spam_blocked");
        }

        // Being fast is a cooldown, not spam: a burst of ordinary messages is refused one at a time and must
        // never add up to a mute. Only content that was actually blocked counts as a strike.
        var strikes = 1;
        if (reason.Value != SpamReason.RateLimit)
        {
            strikes = await _uow.SpamIncidents.CountAsync(
                i => i.TeamId == member.TeamId && i.UserId == member.UserId && i.CreatedAt >= strikeSince
                     && i.Reason != SpamReason.RateLimit,
                cancellationToken) + 1;
        }

        var mute = strikes >= _options.StrikesBeforeMute;

        await _uow.SpamIncidents.AddAsync(new SpamIncident
        {
            TeamId = member.TeamId,
            ChannelId = channelId,
            UserId = member.UserId,
            Reason = reason.Value,
            Action = mute ? SpamAction.Muted : SpamAction.Flagged,
            ContentSample = sample,
            CreatedAt = now
        }, cancellationToken);

        if (mute)
        {
            member.MutedUntil = now.AddMinutes(_options.MuteMinutes);
            _uow.TeamMembers.Update(member);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        if (!mute)
        {
            throw new ConflictException(Describe(reason.Value), "spam_blocked");
        }

        var user = await _uow.Users.GetByIdAsync(member.UserId, cancellationToken);
        await _notifier.NotifyMemberMuteChangedAsync(member.TeamId, member.UserId, member.MutedUntil, cancellationToken);
        if (member.Team is not null)
        {
            await _notifications.CreateAsync(member.Team.OwnerId, "SpamMuted",
                $"{user?.FullName ?? "A member"} was muted for spam in {member.Team.TeamName}.", member.TeamId, cancellationToken);
        }

        throw new ConflictException($"You were muted for {_options.MuteMinutes} minutes because of repeated spam.", "spam_muted");
    }

    private async Task<SpamReason?> DetectAsync(string userId, string content, DateTime now, CancellationToken cancellationToken)
    {
        if (SpamText.ContainsProfanity(content, _options.ProfanityWords))
        {
            return SpamReason.Profanity;
        }

        if (LinkPattern.Matches(content).Count > _options.MaxLinks)
        {
            return SpamReason.ExcessiveLinks;
        }

        if (Regex.IsMatch(content, $@"(\S)\1{{{_options.MaxRepeatedCharacters - 1},}}"))
        {
            return SpamReason.RepeatedCharacters;
        }

        var letters = content.Count(char.IsLetter);
        if (letters >= _options.CapsMinLength && (double)content.Count(char.IsUpper) / letters > _options.CapsRatio)
        {
            return SpamReason.ExcessiveCaps;
        }

        if (SpamText.LooksLikeGibberish(content, _options))
        {
            return SpamReason.Gibberish;
        }

        var windowStart = now.AddSeconds(-_options.WindowSeconds);
        if (await _uow.ChannelMessages.CountByUserSinceAsync(userId, windowStart, cancellationToken) >= _options.MaxMessagesPerWindow)
        {
            return SpamReason.RateLimit;
        }

        var duplicateStart = now.AddSeconds(-_options.DuplicateWindowSeconds);
        if (await _uow.ChannelMessages.CountDuplicatesSinceAsync(userId, content, duplicateStart, cancellationToken) >= _options.MaxDuplicateMessages)
        {
            return SpamReason.DuplicateMessage;
        }

        return null;
    }

    private static string Describe(SpamReason reason) => reason switch
    {
        SpamReason.RateLimit => "You are sending messages too fast. Slow down for a moment.",
        SpamReason.DuplicateMessage => "You already sent that message. Please avoid repeating yourself.",
        SpamReason.ExcessiveLinks => "Too many links in one message.",
        SpamReason.ExcessiveCaps => "Please avoid writing in all capitals.",
        SpamReason.RepeatedCharacters => "Please avoid long runs of repeated characters.",
        SpamReason.Profanity => "Please keep the chat free of profanity.",
        SpamReason.Gibberish => "That message reads as gibberish. Please write real words.",
        _ => "That message looks like spam."
    };
}
