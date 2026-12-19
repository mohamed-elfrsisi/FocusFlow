using FocusFlow.BLL.Services.Implementations.Ai;
using FocusFlow.PL.Localization;

namespace FocusFlow.PL.Controllers.Ai;

[ApiController]
[Authorize]
[Route("api/ai")]
public class AiController : ControllerBase
{
    private readonly IAiAssistantService _assistant;
    private readonly ILibraryChatService _libraryChat;
    private readonly ITeamAccessGuard _guard;
    private readonly IChannelMessageService _messages;

    public AiController(IAiAssistantService assistant, ILibraryChatService libraryChat, ITeamAccessGuard guard, IChannelMessageService messages)
    {
        _assistant = assistant;
        _libraryChat = libraryChat;
        _guard = guard;
        _messages = messages;
    }

    [HttpPost("tasks/breakdown")]
    public async Task<IActionResult> Breakdown([FromBody] AiBreakdownRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.BreakdownTaskAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("dashboard/day-plan")]
    public async Task<IActionResult> DayPlan([FromBody] AiPlanRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.PlanDayAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("dashboard/explain")]
    public async Task<IActionResult> Explain([FromBody] AiDashboardFactsRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.ExplainDashboardAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("tasks/summarize")]
    public async Task<IActionResult> SummarizeTasks([FromBody] AiTaskSummaryRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.SummarizeTasksAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("library/summarize")]
    public async Task<IActionResult> SummarizeLibrary([FromBody] AiLibrarySummaryRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.SummarizeLibraryAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("me/report")]
    public async Task<IActionResult> SelfReport([FromBody] AiSelfReportRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.SelfReportAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("team/coach")]
    public async Task<IActionResult> TeamCoach([FromBody] AiTeamCoachRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.TeamCoachAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("team/spam-report")]
    public async Task<IActionResult> SpamReport([FromBody] AiSpamReportRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _assistant.SpamReportAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("library/{itemId:int}/chat")]
    public async Task<IActionResult> LibraryChat(int itemId, [FromBody] AiLibraryChatRequest request, CancellationToken cancellationToken)
        => await RunAsync(() => _libraryChat.AskAsync(User.GetUserId(), itemId, request, cancellationToken));

    /// <summary>Owner-only: reads the latest channel messages and flags members who look like spammers.</summary>
    [HttpPost("teams/{teamId:int}/channels/{channelId:int}/spam-scan")]
    public async Task<IActionResult> ChannelSpamScan(int teamId, int channelId, CancellationToken cancellationToken)
    {
        var ownerId = User.GetUserId();
        await _guard.EnsureOwnerAsync(ownerId, teamId, cancellationToken);
        var recent = await _messages.GetMessagesAsync(ownerId, teamId, channelId, null, null, 100, cancellationToken);
        var batch = recent
            .Where(m => !m.IsDeleted && !string.IsNullOrWhiteSpace(m.Content))
            .Select(m => new AiChannelSpamMessageDto(m.SenderId, m.SenderName, m.Content, m.CreatedAt))
            .ToList();
        return await RunAsync(() => _assistant.ScanChannelSpamAsync(ownerId, batch, cancellationToken));
    }

    private async Task<IActionResult> RunAsync<T>(Func<Task<T?>> action) where T : class
    {
        try
        {
            var result = await action();
            return result is null
                ? StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    error = "ai_unavailable",
                    message = ServerMessages.Localize("The AI assistant is not available right now. Everything else still works.")
                })
                : Ok(result);
        }
        catch (AiQuotaExceededException)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                error = "ai_quota_exceeded",
                message = ServerMessages.Localize("You have used today's AI requests. Try again tomorrow.")
            });
        }
    }
}
