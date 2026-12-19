namespace FocusFlow.BLL.Services.Abstractions.Ai;

public interface IAiAssistantService
{
    Task<AiBreakdownDto?> BreakdownTaskAsync(string userId, AiBreakdownRequest request, CancellationToken cancellationToken = default);
    Task<AiDayPlanDto?> PlanDayAsync(string userId, AiPlanRequest request, CancellationToken cancellationToken = default);
    Task<AiTextDto?> ExplainDashboardAsync(string userId, AiDashboardFactsRequest request, CancellationToken cancellationToken = default);
    Task<AiTextDto?> SummarizeTasksAsync(string userId, AiTaskSummaryRequest request, CancellationToken cancellationToken = default);
    Task<AiTextDto?> SummarizeLibraryAsync(string userId, AiLibrarySummaryRequest request, CancellationToken cancellationToken = default);
    Task<AiSelfReportDto?> SelfReportAsync(string userId, AiSelfReportRequest request, CancellationToken cancellationToken = default);
    Task<AiTeamCoachDto?> TeamCoachAsync(string userId, AiTeamCoachRequest request, CancellationToken cancellationToken = default);
    Task<AiSpamReportDto?> SpamReportAsync(string userId, AiSpamReportRequest request, CancellationToken cancellationToken = default);
    /// <summary>Team-owner scan: finds the senders in a channel who look like spammers. Rules first, AI second.</summary>
    Task<AiChannelSpamScanDto?> ScanChannelSpamAsync(string ownerId, IReadOnlyList<AiChannelSpamMessageDto> messages, CancellationToken cancellationToken = default);
}
