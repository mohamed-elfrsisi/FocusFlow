namespace FocusFlow.DAL.Repositories;

public interface IGoalRepository : IGenericRepository<Goal>
{
    Task<List<Goal>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<Goal?> GetAsync(int userId, GoalType goalType, CancellationToken cancellationToken = default);
}
