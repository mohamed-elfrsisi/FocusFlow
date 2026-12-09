namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IPresenceService
{
    Task<IReadOnlyList<CommunityMemberDto>> GetMembersAsync(string userId, int teamId, CancellationToken cancellationToken = default);
}
