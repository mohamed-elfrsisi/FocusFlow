namespace FocusFlow.PL.Controllers.Administration;

[ApiController]
[Authorize(Policy = Permissions.ViewTeams)]
[EnableRateLimiting("admin")]
[Route("api/admin/teams")]
public class AdminTeamsController : ControllerBase
{
    private readonly IAdminTeamService _teams;

    public AdminTeamsController(IAdminTeamService teams)
    {
        _teams = teams;
    }

    [HttpGet]
    public async Task<IActionResult> Teams(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _teams.GetTeamsAsync(search, status, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken cancellationToken)
        => Ok(await _teams.GetTeamAsync(id, cancellationToken));

    [HttpPost("{id:int}/lock")]
    [Authorize(Policy = Permissions.LockTeams)]
    public async Task<IActionResult> Lock(int id, [FromBody] AdminTeamActionRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.LockAsync(User.GetUserId(), id, request.Reason, cancellationToken));

    [HttpPost("{id:int}/unlock")]
    [Authorize(Policy = Permissions.UnlockTeams)]
    public async Task<IActionResult> Unlock(int id, [FromBody] AdminTeamActionRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.UnlockAsync(User.GetUserId(), id, request.Reason, cancellationToken));

    [HttpPost("{id:int}/transfer-ownership")]
    [Authorize(Policy = Permissions.TransferOwnership)]
    public async Task<IActionResult> Transfer(int id, [FromBody] AdminTransferOwnershipRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.TransferOwnershipAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.CreateTeams)]
    public async Task<IActionResult> Create([FromBody] AdminCreateTeamRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.CreateTeamAsync(User.GetUserId(), request, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize(Policy = Permissions.UpdateTeams)]
    public async Task<IActionResult> Update(int id, [FromBody] AdminUpdateTeamRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.UpdateTeamAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id:int}/members")]
    [Authorize(Policy = Permissions.ManageTeamMembers)]
    public async Task<IActionResult> AddMember(int id, [FromBody] AdminTeamMemberRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.AddMemberAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpDelete("{id:int}/members/{userId}")]
    [Authorize(Policy = Permissions.ManageTeamMembers)]
    public async Task<IActionResult> RemoveMember(int id, string userId, [FromQuery] string reason, CancellationToken cancellationToken)
        => Ok(await _teams.RemoveMemberAsync(User.GetUserId(), id, userId, reason, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Permissions.DeleteTeams)]
    public async Task<IActionResult> Delete(int id, [FromQuery] string reason, CancellationToken cancellationToken)
    {
        await _teams.DeleteTeamAsync(User.GetUserId(), id, reason, cancellationToken);
        return NoContent();
    }
}
