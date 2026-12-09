namespace FocusFlow.BLL.Services.Implementations.Community;

public class TeamAccessGuard : ITeamAccessGuard
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public TeamAccessGuard(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<TeamMember> EnsureMemberAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        var member = await _uow.Teams.GetMembershipAsync(teamId, userId, cancellationToken)
            ?? throw new ForbiddenException("You are not a member of this team.", "not_team_member");
        if (member.Team is { IsLocked: true })
        {
            throw new ForbiddenException("This team is locked by an administrator.", "team_locked");
        }

        return member;
    }

    public async Task<TeamMember> EnsureOwnerAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        var member = await EnsureMemberAsync(userId, teamId, cancellationToken);
        if (member.Role != TeamRole.Owner)
        {
            throw new ForbiddenException("Only the team owner can do this.", "owner_only");
        }

        return member;
    }

    public void EnsureCanSpeak(TeamMember member)
    {
        if (member.MutedUntil.HasValue && member.MutedUntil.Value > _clock.UtcNow)
        {
            var minutes = Math.Max(1, (int)Math.Ceiling((member.MutedUntil.Value - _clock.UtcNow).TotalMinutes));
            throw new ForbiddenException($"You are muted in this team for about {minutes} more minute(s).", "muted");
        }
    }
}
