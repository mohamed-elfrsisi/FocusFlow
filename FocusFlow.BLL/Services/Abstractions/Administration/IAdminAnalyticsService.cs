namespace FocusFlow.BLL.Services.Abstractions.Administration;

public interface IAdminAnalyticsService
{
    Task<AdminUserAnalyticsDto> GetUserAnalyticsAsync(string userId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<AdminTeamAnalyticsDto> GetTeamAnalyticsAsync(int teamId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<AdminGlobalAnalyticsDto> GetGlobalAnalyticsAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
    Task<AdminAudienceDto> GetAudienceAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
}
