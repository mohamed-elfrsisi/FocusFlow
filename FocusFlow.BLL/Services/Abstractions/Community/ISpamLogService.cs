namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface ISpamLogService
{
    Task<SpamOverviewDto> GetOverviewAsync(string ownerId, int teamId, CancellationToken cancellationToken = default);
    Task MuteAsync(string ownerId, int teamId, string targetUserId, MuteMemberRequest request, CancellationToken cancellationToken = default);
    Task UnmuteAsync(string ownerId, int teamId, string targetUserId, CancellationToken cancellationToken = default);
}
