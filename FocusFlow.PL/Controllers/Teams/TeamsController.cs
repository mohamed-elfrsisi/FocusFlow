namespace FocusFlow.PL.Controllers.Teams;

[ApiController]
[Authorize]
[Route("api/teams")]
public class TeamsController : ControllerBase
{
    private readonly ITeamService _teams;

    public TeamsController(ITeamService teams)
    {
        _teams = teams;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => Ok(await _teams.GetTeamsAsync(User.GetUserId(), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTeamRequest request, CancellationToken cancellationToken)
    {
        var team = await _teams.CreateTeamAsync(User.GetUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, team);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string name, CancellationToken cancellationToken)
        => Ok(await _teams.SearchTeamsAsync(name, cancellationToken));

    [HttpPost("{id:int}/join-request")]
    public async Task<IActionResult> RequestJoin(int id, CancellationToken cancellationToken)
        => Ok(await _teams.RequestJoinAsync(User.GetUserId(), id, cancellationToken));

    [AllowAnonymous]
    [HttpGet("invite/{joinToken}")]
    public async Task<IActionResult> PreviewInvite(string joinToken, CancellationToken cancellationToken)
        => Ok(await _teams.PreviewInviteAsync(joinToken, cancellationToken));

    [HttpPost("invite/{joinToken}/join")]
    public async Task<IActionResult> JoinInvite(string joinToken, CancellationToken cancellationToken)
        => Ok(await _teams.JoinByInviteAsync(User.GetUserId(), joinToken, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRoom(int id, CancellationToken cancellationToken)
        => Ok(await _teams.GetTeamRoomAsync(User.GetUserId(), id, cancellationToken));

    [HttpPut("{id:int}/access")]
    public async Task<IActionResult> SetAccess(int id, [FromBody] AccessModeRequest request, CancellationToken cancellationToken)
    {
        await _teams.SetAccessAsync(User.GetUserId(), id, request, cancellationToken);
        return Ok(new MessageResponse(ServerMessages.Localize("Access updated.")));
    }

    [HttpGet("{id:int}/requests")]
    public async Task<IActionResult> GetRequests(int id, CancellationToken cancellationToken)
        => Ok(await _teams.GetPendingRequestsAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/requests/{invitationId:int}/accept")]
    public async Task<IActionResult> Accept(int id, int invitationId, CancellationToken cancellationToken)
        => Ok(await _teams.AcceptRequestAsync(User.GetUserId(), id, invitationId, cancellationToken));

    [HttpPost("{id:int}/requests/{invitationId:int}/reject")]
    public async Task<IActionResult> Reject(int id, int invitationId, CancellationToken cancellationToken)
    {
        await _teams.RejectRequestAsync(User.GetUserId(), id, invitationId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/leave")]
    public async Task<IActionResult> Leave(int id, CancellationToken cancellationToken)
        => Ok(await _teams.LeaveTeamAsync(User.GetUserId(), id, cancellationToken));

    [HttpGet("{id:int}/messages")]
    public async Task<IActionResult> GetMessages(int id, [FromQuery] int? before, [FromQuery] int limit, CancellationToken cancellationToken)
        => Ok(await _teams.GetMessagesAsync(User.GetUserId(), id, before, limit <= 0 ? 50 : limit, cancellationToken));

    [HttpPost("{id:int}/messages")]
    public async Task<IActionResult> SendMessage(int id, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _teams.SendMessageAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpGet("{id:int}/tasks")]
    public async Task<IActionResult> GetTasks(int id, CancellationToken cancellationToken)
        => Ok(await _teams.GetTeamTasksAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/tasks")]
    public async Task<IActionResult> CreateTask(int id, [FromBody] CreateTeamTaskRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _teams.CreateTeamTaskAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPatch("{id:int}/tasks/{taskId:int}")]
    public async Task<IActionResult> UpdateTask(int id, int taskId, [FromBody] UpdateTeamTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.UpdateTeamTaskAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpPost("{id:int}/tasks/assign")]
    public async Task<IActionResult> AssignTask(int id, [FromBody] AssignTeamTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.AssignTaskAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id:int}/tasks/{taskId:int}/respond")]
    public async Task<IActionResult> RespondToTask(int id, int taskId, [FromBody] RespondTeamTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.RespondToAssignedTaskAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpPatch("{id:int}/tasks/{taskId:int}/my-priority")]
    public async Task<IActionResult> SetMyTaskPriority(int id, int taskId, [FromBody] SetTeamTaskPriorityRequest request, CancellationToken cancellationToken)
        => Ok(await _teams.SetMyTaskPriorityAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpDelete("{id:int}/tasks/{taskId:int}")]
    public async Task<IActionResult> DeleteTask(int id, int taskId, CancellationToken cancellationToken)
    {
        await _teams.DeleteTeamTaskAsync(User.GetUserId(), id, taskId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/leaderboard")]
    public async Task<IActionResult> Leaderboard(int id, CancellationToken cancellationToken)
        => Ok(await _teams.GetLeaderboardAsync(User.GetUserId(), id, cancellationToken));
}
