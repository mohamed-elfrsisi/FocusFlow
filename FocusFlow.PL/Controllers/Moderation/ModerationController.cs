namespace FocusFlow.PL.Controllers.Moderation;

[ApiController]
[Authorize]
[Route("api/moderation")]
public class ModerationController : ControllerBase
{
    private readonly IAdminModerationService _moderation;

    public ModerationController(IAdminModerationService moderation)
    {
        _moderation = moderation;
    }

    [HttpPost("reports")]
    public async Task<IActionResult> SubmitReport([FromBody] SubmitReportRequest request, CancellationToken cancellationToken)
    {
        var report = await _moderation.SubmitReportAsync(User.GetUserId(), request, cancellationToken);
        return Ok(new { reportId = report.ReportId, status = report.Status.ToString() });
    }

    [HttpGet("warnings")]
    public async Task<IActionResult> MyWarnings(CancellationToken cancellationToken)
        => Ok(await _moderation.GetMyWarningsAsync(User.GetUserId(), cancellationToken));

    [HttpGet("appeals")]
    public async Task<IActionResult> MyAppeals(CancellationToken cancellationToken)
        => Ok(await _moderation.GetMyAppealsAsync(User.GetUserId(), cancellationToken));

    [HttpPost("appeals")]
    public async Task<IActionResult> SubmitAppeal([FromBody] SubmitAppealRequest request, CancellationToken cancellationToken)
    {
        var appeal = await _moderation.SubmitAppealAsync(User.GetUserId(), request, cancellationToken);
        return Ok(new { appealId = appeal.ModerationAppealId, status = appeal.Status.ToString() });
    }
}
