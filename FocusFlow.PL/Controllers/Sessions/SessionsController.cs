namespace FocusFlow.PL.Controllers.Sessions;

[ApiController]
[Authorize]
[Route("api/sessions")]
public class SessionsController : ControllerBase
{
    private readonly ISessionService _sessions;

    public SessionsController(ISessionService sessions)
    {
        _sessions = sessions;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _sessions.CreateSessionAsync(User.GetUserId(), request, cancellationToken));

    [HttpGet("active")]
    public async Task<IActionResult> Active(CancellationToken cancellationToken)
        => Ok(await _sessions.GetActiveSessionAsync(User.GetUserId(), cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => Ok(await _sessions.GetSessionAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/join")]
    public async Task<IActionResult> Join(int id, CancellationToken cancellationToken)
        => Ok(await _sessions.JoinSessionAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/leave")]
    public async Task<IActionResult> Leave(int id, CancellationToken cancellationToken)
    {
        await _sessions.LeaveSessionAsync(User.GetUserId(), id, cancellationToken);
        return Ok(new MessageResponse(ServerMessages.Localize("You left the session.")));
    }

    [HttpPost("{id:int}/close")]
    public async Task<IActionResult> Close(int id, CancellationToken cancellationToken)
        => Ok(await _sessions.CloseSessionAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/timer")]
    public async Task<IActionResult> Timer(int id, [FromBody] TimerActionRequest request, CancellationToken cancellationToken)
        => Ok(await _sessions.TimerActionAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpGet("{id:int}/timer")]
    public async Task<IActionResult> GetTimer(int id, CancellationToken cancellationToken)
        => Ok(await _sessions.GetTimerAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/tasks")]
    public async Task<IActionResult> AddTask(int id, [FromBody] AddSessionTaskRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _sessions.AddTaskAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPatch("{id:int}/tasks/{taskId:int}/check")]
    public async Task<IActionResult> CheckTask(int id, int taskId, [FromBody] CheckSessionTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _sessions.CheckTaskAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpPost("{id:int}/tasks/assign")]
    public async Task<IActionResult> AssignTask(int id, [FromBody] AssignSessionTaskRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _sessions.AssignTaskToParticipantAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPost("{id:int}/tasks/{taskId:int}/respond")]
    public async Task<IActionResult> RespondToTask(int id, int taskId, [FromBody] RespondSessionTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _sessions.RespondToAssignedTaskAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpPatch("{id:int}/tasks/{taskId:int}/my-priority")]
    public async Task<IActionResult> SetAssignedTaskPriority(int id, int taskId, [FromBody] SetSessionTaskPriorityRequest request, CancellationToken cancellationToken)
        => Ok(await _sessions.SetAssignedTaskPriorityAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpDelete("{id:int}/tasks/{taskId:int}")]
    public async Task<IActionResult> RemoveTask(int id, int taskId, CancellationToken cancellationToken)
    {
        await _sessions.RemoveTaskAsync(User.GetUserId(), id, taskId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/shared-tasks")]
    public async Task<IActionResult> GetSharedTasks(int id, CancellationToken cancellationToken)
        => Ok(await _sessions.GetSharedTasksAsync(User.GetUserId(), id, cancellationToken));

    [HttpPost("{id:int}/shared-tasks")]
    public async Task<IActionResult> AddSharedTask(int id, [FromBody] CreateTeamTaskRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _sessions.AddSharedTaskAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPatch("{id:int}/shared-tasks/{taskId:int}")]
    public async Task<IActionResult> UpdateSharedTask(int id, int taskId, [FromBody] UpdateTeamTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _sessions.UpdateSharedTaskAsync(User.GetUserId(), id, taskId, request, cancellationToken));

    [HttpDelete("{id:int}/shared-tasks/{taskId:int}")]
    public async Task<IActionResult> DeleteSharedTask(int id, int taskId, CancellationToken cancellationToken)
    {
        await _sessions.DeleteSharedTaskAsync(User.GetUserId(), id, taskId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/messages")]
    public async Task<IActionResult> SendMessage(int id, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _sessions.SendMessageAsync(User.GetUserId(), id, request, cancellationToken));
}
