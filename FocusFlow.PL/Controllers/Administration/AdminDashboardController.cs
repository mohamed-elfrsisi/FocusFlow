namespace FocusFlow.PL.Controllers.Administration;

[ApiController]
[Authorize(Policy = Permissions.ViewDashboard)]
[EnableRateLimiting("admin")]
[Route("api/admin")]
public class AdminDashboardController : ControllerBase
{
    private readonly IAdminDashboardService _dashboard;
    private readonly IAdminPerformanceService _performance;

    public AdminDashboardController(IAdminDashboardService dashboard, IAdminPerformanceService performance)
    {
        _dashboard = dashboard;
        _performance = performance;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken)
        => Ok(await _dashboard.GetOverviewAsync(cancellationToken));

    [HttpGet("audit-logs")]
    [Authorize(Policy = Permissions.ViewAuditLogs)]
    public async Task<IActionResult> AuditLogs(
        [FromQuery] string? search,
        [FromQuery] string? action,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
        => Ok(await _dashboard.GetAuditLogsAsync(search, action, page, pageSize, cancellationToken));

    [HttpGet("performance")]
    [Authorize(Policy = Permissions.ViewPerformanceAnalytics)]
    public async Task<IActionResult> Performance(CancellationToken cancellationToken)
        => Ok(await _performance.GetPerformanceAsync(cancellationToken));

    [HttpPost("performance/check")]
    [Authorize(Policy = Permissions.ViewPerformanceAnalytics)]
    public async Task<IActionResult> RunPerformanceCheck([FromQuery] string mode = "desktop", CancellationToken cancellationToken = default)
        => Ok(await _performance.RunCheckAsync(mode, cancellationToken));
}
