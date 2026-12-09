namespace FocusFlow.PL.Controllers.Planning;

[ApiController]
[Authorize]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;

    public TasksController(ITaskService tasks)
    {
        _tasks = tasks;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateOnly? date, [FromQuery] string? status, CancellationToken cancellationToken)
        => Ok(await _tasks.GetTasksAsync(User.GetUserId(), date, status, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await _tasks.CreateTaskAsync(User.GetUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, task);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTaskRequest request, CancellationToken cancellationToken)
        => Ok(await _tasks.UpdateTaskAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpPatch("{id:int}/done")]
    public async Task<IActionResult> SetDone(int id, [FromBody] SetTaskDoneRequest request, CancellationToken cancellationToken)
        => Ok(await _tasks.SetDoneAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _tasks.DeleteTaskAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }
}
