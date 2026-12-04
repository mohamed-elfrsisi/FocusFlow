using FocusFlow.BLL.Security;

namespace FocusFlow.PL.Controllers;

[ApiController]
[Authorize(Policy = Permissions.ViewDashboard)]
[EnableRateLimiting("admin")]
[Route("api/admin/analytics")]
public class AdminAnalyticsController : ControllerBase
{
    private readonly IAdminAnalyticsService _analytics;

    public AdminAnalyticsController(IAdminAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("users/{id}")]
    [Authorize(Policy = Permissions.ViewUserAnalytics)]
    public async Task<IActionResult> UserAnalytics(string id, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await _analytics.GetUserAnalyticsAsync(id, from, to, cancellationToken));

    [HttpGet("teams/{id:int}")]
    [Authorize(Policy = Permissions.ViewTeamAnalytics)]
    public async Task<IActionResult> TeamAnalytics(int id, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await _analytics.GetTeamAnalyticsAsync(id, from, to, cancellationToken));

    [HttpGet("global")]
    [Authorize(Policy = Permissions.ViewGlobalAnalytics)]
    public async Task<IActionResult> Global([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await _analytics.GetGlobalAnalyticsAsync(from, to, cancellationToken));

    [HttpGet("audience")]
    [Authorize(Policy = Permissions.ViewGlobalAnalytics)]
    public async Task<IActionResult> Audience([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        => Ok(await _analytics.GetAudienceAsync(from, to, cancellationToken));
}
