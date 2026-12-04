namespace FocusFlow.BLL.Services.Abstraction;

public interface IGoalService
{
    Task<IReadOnlyList<GoalDto>> GetGoalsAsync(string userId, CancellationToken cancellationToken = default);
    Task<GoalDto> UpdateGoalAsync(string userId, string goalType, UpdateGoalRequest request, CancellationToken cancellationToken = default);
}
