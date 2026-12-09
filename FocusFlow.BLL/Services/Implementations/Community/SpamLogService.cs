namespace FocusFlow.BLL.Services.Implementations.Community;

public class SpamLogService : ISpamLogService
{
    private readonly IUnitOfWork _uow;
    private readonly ITeamAccessGuard _guard;
    private readonly IClock _clock;
    private readonly ICommunityNotifier _notifier;
    private readonly INotificationService _notifications;

    public SpamLogService(IUnitOfWork uow, ITeamAccessGuard guard, IClock clock, ICommunityNotifier notifier, INotificationService notifications)
    {
        _uow = uow;
        _guard = guard;
        _clock = clock;
        _notifier = notifier;
        _notifications = notifications;
    }

    public async Task<SpamOverviewDto> GetOverviewAsync(string ownerId, int teamId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(ownerId, teamId, cancellationToken);
        var incidents = await _uow.SpamIncidents.Query().AsNoTracking()
            .Include(i => i.User)
            .Where(i => i.TeamId == teamId)
            .OrderByDescending(i => i.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        var now = _clock.UtcNow;
        var muted = await _uow.TeamMembers.Query().AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.TeamId == teamId && m.MutedUntil != null && m.MutedUntil > now)
            .ToListAsync(cancellationToken);

        return new SpamOverviewDto(
            incidents.Select(i => new SpamIncidentDto(i.IncidentId, i.ChannelId, i.UserId, i.User?.FullName ?? string.Empty,
                i.Reason.ToString(), i.Action.ToString(), i.ContentSample, i.CreatedAt)).ToList(),
            muted.Select(m => new MutedMemberDto(m.UserId, m.User?.FullName ?? string.Empty, m.MutedUntil!.Value)).ToList());
    }

    public async Task MuteAsync(string ownerId, int teamId, string targetUserId, MuteMemberRequest request, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(ownerId, teamId, cancellationToken);
        if (targetUserId == ownerId)
        {
            throw new ValidationException("You cannot mute yourself.");
        }

        if (request.Minutes is < 1 or > 10080)
        {
            throw new ValidationException("Mute duration must be between 1 minute and 7 days.", new { field = "minutes" });
        }

        var target = await _uow.Teams.GetMembershipAsync(teamId, targetUserId, cancellationToken)
            ?? throw new NotFoundException("Member not found.");
        target.MutedUntil = _clock.UtcNow.AddMinutes(request.Minutes);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyMemberMuteChangedAsync(teamId, targetUserId, target.MutedUntil, cancellationToken);
        await _notifications.CreateAsync(targetUserId, "SpamMuted", $"The owner of {target.Team.TeamName} muted you for {request.Minutes} minute(s).", teamId, cancellationToken);
    }

    public async Task UnmuteAsync(string ownerId, int teamId, string targetUserId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(ownerId, teamId, cancellationToken);
        var target = await _uow.Teams.GetMembershipAsync(teamId, targetUserId, cancellationToken)
            ?? throw new NotFoundException("Member not found.");
        target.MutedUntil = null;
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyMemberMuteChangedAsync(teamId, targetUserId, null, cancellationToken);
    }
}
