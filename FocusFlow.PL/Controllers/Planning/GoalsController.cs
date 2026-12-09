namespace FocusFlow.PL.Controllers.Planning;

[ApiController]
[Authorize]
[Route("api/goals")]
public class GoalsController : ControllerBase
{
    private readonly IGoalService _goals;

    public GoalsController(IGoalService goals)
    {
        _goals = goals;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => Ok(await _goals.GetGoalsAsync(User.GetUserId(), cancellationToken));

    [HttpPut("{goalType}")]
    public async Task<IActionResult> Update(string goalType, [FromBody] UpdateGoalRequest request, CancellationToken cancellationToken)
        => Ok(await _goals.UpdateGoalAsync(User.GetUserId(), goalType, request, cancellationToken));
}
