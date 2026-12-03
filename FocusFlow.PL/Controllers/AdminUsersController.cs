namespace FocusFlow.PL.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[EnableRateLimiting("admin")]
[Route("api/admin")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUsers;

    public AdminUsersController(IAdminUserService adminUsers)
    {
        _adminUsers = adminUsers;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken cancellationToken)
        => Ok(await _adminUsers.GetOverviewAsync(cancellationToken));

    [HttpGet("users")]
    public async Task<IActionResult> Users([FromQuery] string? search, CancellationToken cancellationToken)
        => Ok(await _adminUsers.GetUsersAsync(search, cancellationToken));

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs(CancellationToken cancellationToken)
        => Ok(await _adminUsers.GetAuditLogsAsync(cancellationToken));

    [HttpPost("users/{id:int}/promote")]
    public async Task<IActionResult> Promote(int id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.PromoteAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("users/{id:int}/demote")]
    public async Task<IActionResult> Demote(int id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.DemoteAsync(User.GetUserId(), id, cancellationToken));
}
