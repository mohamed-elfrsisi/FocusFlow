namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface ITeamAccessGuard
{
    Task<TeamMember> EnsureMemberAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task<TeamMember> EnsureOwnerAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    void EnsureCanSpeak(TeamMember member);
}
