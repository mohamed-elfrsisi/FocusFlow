namespace FocusFlow.BLL.Services.Implementation;

public class GoalService : IGoalService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public GoalService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<IReadOnlyList<GoalDto>> GetGoalsAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var goals = await _uow.Goals.GetForUserAsync(userId, cancellationToken);
            return goals.Select(GoalMapper.ToDto).ToList();
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<GoalDto> UpdateGoalAsync(string userId, string goalType, UpdateGoalRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var type = InputValidator.GoalType(goalType);
            var target = InputValidator.PositiveTarget(request.TargetTasks);
            var goal = await _uow.Goals.GetAsync(userId, type, cancellationToken);

            if (goal is null)
            {
                goal = new Goal
                {
                    UserId = userId,
                    GoalType = type,
                    TargetTasks = target,
                    StartDate = DateOnly.FromDateTime(_clock.UtcNow)
                };
                await _uow.Goals.AddAsync(goal, cancellationToken);
            }
            else
            {
                goal.TargetTasks = target;
            }

            await _uow.SaveChangesAsync(cancellationToken);
            return GoalMapper.ToDto(goal);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }
}
