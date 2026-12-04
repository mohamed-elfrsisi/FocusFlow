using FocusFlow.BLL.Security;

namespace FocusFlow.PL.Controllers;

[ApiController]
[Authorize(Policy = Permissions.ViewUsers)]
[EnableRateLimiting("admin")]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUsers;

    public AdminUsersController(IAdminUserService adminUsers)
    {
        _adminUsers = adminUsers;
    }

    [HttpGet]
    public async Task<IActionResult> Users(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? status,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _adminUsers.GetUsersAsync(search, role, status, sort, page, pageSize, cancellationToken));

    [HttpGet("{id}")]
    public async Task<IActionResult> Detail(string id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.GetUserAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = Permissions.CreateUsers)]
    public async Task<IActionResult> Create([FromBody] AdminCreateUserRequest request, CancellationToken cancellationToken)
        => Ok(await _adminUsers.CreateUserAsync(User.GetUserId(), request, cancellationToken));

    [HttpPut("{id}")]
    [Authorize(Policy = Permissions.UpdateUsers)]
    public async Task<IActionResult> Update(string id, [FromBody] AdminUpdateUserRequest request, CancellationToken cancellationToken)
        => Ok(await _adminUsers.UpdateUserAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id}/role")]
    [Authorize(Policy = Permissions.ManageUserRoles)]
    public async Task<IActionResult> SetRole(string id, [FromBody] AdminRoleRequest request, CancellationToken cancellationToken)
        => Ok(await _adminUsers.SetRoleAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id}/promote")]
    [Authorize(Policy = Permissions.ManageUserRoles)]
    public async Task<IActionResult> Promote(string id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.PromoteAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id}/demote")]
    [Authorize(Policy = Permissions.ManageUserRoles)]
    public async Task<IActionResult> Demote(string id, CancellationToken cancellationToken)
        => Ok(await _adminUsers.DemoteAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id}/suspend")]
    [Authorize(Policy = Permissions.SuspendUsers)]
    public async Task<IActionResult> Suspend(string id, [FromBody] AdminSuspendRequest request, CancellationToken cancellationToken)
        => Ok(await _adminUsers.SuspendAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id}/ban")]
    [Authorize(Policy = Permissions.BanUsers)]
    public async Task<IActionResult> Ban(string id, [FromBody] AdminBanRequest request, CancellationToken cancellationToken)
        => Ok(await _adminUsers.BanAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id}/restore")]
    [Authorize(Policy = Permissions.RestoreUsers)]
    public async Task<IActionResult> Restore(string id, [FromBody] AdminTeamActionRequest request, CancellationToken cancellationToken)
        => Ok(await _adminUsers.RestoreAsync(User.GetUserId(), id, request.Reason, cancellationToken));

    [HttpDelete("{id}")]
    [Authorize(Policy = Permissions.DeleteUsers)]
    public async Task<IActionResult> Delete(string id, [FromQuery] string reason, CancellationToken cancellationToken)
    {
        await _adminUsers.DeleteUserAsync(User.GetUserId(), id, reason, cancellationToken);
        return NoContent();
    }
}
