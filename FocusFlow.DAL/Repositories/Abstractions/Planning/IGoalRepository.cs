namespace FocusFlow.DAL.Repositories.Abstractions.Planning;

public interface IGoalRepository : IGenericRepository<Goal>
{
    Task<List<Goal>> GetForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<Goal?> GetAsync(string userId, GoalType goalType, CancellationToken cancellationToken = default);
}
