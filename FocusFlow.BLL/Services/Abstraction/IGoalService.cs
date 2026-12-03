namespace FocusFlow.BLL.Services.Abstraction;

public interface IGoalService
{
    Task<IReadOnlyList<GoalDto>> GetGoalsAsync(int userId, CancellationToken cancellationToken = default);
    Task<GoalDto> UpdateGoalAsync(int userId, string goalType, UpdateGoalRequest request, CancellationToken cancellationToken = default);
}
