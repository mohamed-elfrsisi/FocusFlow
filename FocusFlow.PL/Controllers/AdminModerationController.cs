using FocusFlow.BLL.Security;

namespace FocusFlow.PL.Controllers;

[ApiController]
[Authorize(Policy = Permissions.ViewReports)]
[EnableRateLimiting("admin")]
[Route("api/admin/moderation")]
public class AdminModerationController : ControllerBase
{
    private readonly IAdminModerationService _moderation;

    public AdminModerationController(IAdminModerationService moderation)
    {
        _moderation = moderation;
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? reason,
        [FromQuery] string? targetType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _moderation.GetReportsAsync(search, status, reason, targetType, page, pageSize, cancellationToken));

    [HttpGet("reports/{id:int}")]
    public async Task<IActionResult> Report(int id, [FromQuery] string? reviewReason, CancellationToken cancellationToken)
        => Ok(await _moderation.GetReportAsync(User.GetUserId(), id, reviewReason, cancellationToken));

    [HttpPost("reports/{id:int}/action")]
    [Authorize(Policy = Permissions.ModerateContent)]
    public async Task<IActionResult> Action(int id, [FromBody] ModerationActionRequest request, CancellationToken cancellationToken)
        => Ok(await _moderation.TakeActionAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpGet("queue")]
    [Authorize(Policy = Permissions.ManageReports)]
    public async Task<IActionResult> Queue(CancellationToken cancellationToken)
        => Ok(await _moderation.GetQueueAsync(cancellationToken));

    [HttpGet("warnings")]
    [Authorize(Policy = Permissions.ManageWarnings)]
    public async Task<IActionResult> Warnings([FromQuery] string? search, CancellationToken cancellationToken)
        => Ok(await _moderation.GetWarningsAsync(search, cancellationToken));

    [HttpPost("warnings/{id:int}/cancel")]
    [Authorize(Policy = Permissions.ManageWarnings)]
    public async Task<IActionResult> CancelWarning(int id, [FromBody] AdminTeamActionRequest request, CancellationToken cancellationToken)
        => Ok(await _moderation.CancelWarningAsync(User.GetUserId(), id, request.Reason, cancellationToken));

    [HttpGet("restrictions")]
    [Authorize(Policy = Permissions.ManageRestrictions)]
    public async Task<IActionResult> Restrictions([FromQuery] string? search, CancellationToken cancellationToken)
        => Ok(await _moderation.GetRestrictionsAsync(search, cancellationToken));

    [HttpGet("appeals")]
    [Authorize(Policy = Permissions.ManageAppeals)]
    public async Task<IActionResult> Appeals([FromQuery] string? status, CancellationToken cancellationToken)
        => Ok(await _moderation.GetAppealsAsync(status, cancellationToken));

    [HttpPost("appeals/{id:int}/decision")]
    [Authorize(Policy = Permissions.ManageAppeals)]
    public async Task<IActionResult> DecideAppeal(int id, [FromBody] AdminAppealDecisionRequest request, CancellationToken cancellationToken)
        => Ok(await _moderation.DecideAppealAsync(User.GetUserId(), id, request, cancellationToken));
}
