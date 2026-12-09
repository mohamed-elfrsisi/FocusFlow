namespace FocusFlow.BLL.Services.Abstractions.Administration;

public interface IAdminModerationService
{
    Task<AdminReportListDto> GetReportsAsync(string? search, string? status, string? reason, string? targetType, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<AdminReportDetailDto> GetReportAsync(string adminUserId, int reportId, string? reviewReason, CancellationToken cancellationToken = default);
    Task<AdminReportDetailDto> TakeActionAsync(string adminUserId, int reportId, ModerationActionRequest request, CancellationToken cancellationToken = default);
    Task<AdminModerationQueueDto> GetQueueAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminWarningDto>> GetWarningsAsync(string? search, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminRestrictionDto>> GetRestrictionsAsync(string? search, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminAppealDto>> GetAppealsAsync(string? status, CancellationToken cancellationToken = default);
    Task<AdminAppealDto> DecideAppealAsync(string adminUserId, int appealId, AdminAppealDecisionRequest request, CancellationToken cancellationToken = default);
    Task<AdminWarningDto> CancelWarningAsync(string adminUserId, int warningId, string reason, CancellationToken cancellationToken = default);
    Task<Report> SubmitReportAsync(string reporterUserId, SubmitReportRequest request, CancellationToken cancellationToken = default);
    Task<ModerationAppeal> SubmitAppealAsync(string userId, SubmitAppealRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminUserWarningDto>> GetMyWarningsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminAppealDto>> GetMyAppealsAsync(string userId, CancellationToken cancellationToken = default);
}
