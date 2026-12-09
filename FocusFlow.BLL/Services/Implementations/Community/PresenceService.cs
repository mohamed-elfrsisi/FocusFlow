namespace FocusFlow.BLL.Services.Implementations.Community;

public class PresenceService : IPresenceService
{
    private readonly IUnitOfWork _uow;
    private readonly ITeamAccessGuard _guard;
    private readonly IPresenceTracker _presence;
    private readonly IVoiceChannelTracker _voice;
    private readonly INicknameService _nicknames;

    public PresenceService(IUnitOfWork uow, ITeamAccessGuard guard, IPresenceTracker presence, IVoiceChannelTracker voice, INicknameService nicknames)
    {
        _uow = uow;
        _guard = guard;
        _presence = presence;
        _voice = voice;
        _nicknames = nicknames;
    }

    public async Task<IReadOnlyList<CommunityMemberDto>> GetMembersAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        var members = await _uow.Teams.GetMembersAsync(teamId, cancellationToken);
        var nicknames = await _nicknames.EnsureForUsersAsync(members.Select(m => m.UserId).ToList(), cancellationToken);

        return members
            .Select(m => new CommunityMemberDto(
                m.UserId,
                m.User?.FullName ?? string.Empty,
                nicknames.TryGetValue(m.UserId, out var nickname) ? nickname : null,
                ApiUrls.Avatar(m.UserId, m.User?.ProfileImage),
                m.Role.ToString(),
                _presence.IsOnline(m.UserId),
                _voice.GetChannelOfUser(m.UserId),
                m.MutedUntil))
            .OrderByDescending(m => m.IsOnline)
            .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
