namespace FocusFlow.DAL.Repositories;

public class GoalRepository : GenericRepository<Goal>, IGoalRepository
{
    public GoalRepository(Data.FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<Goal>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking().Where(g => g.UserId == userId).OrderBy(g => g.GoalType).ToListAsync(cancellationToken);

    public Task<Goal?> GetAsync(int userId, GoalType goalType, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(g => g.UserId == userId && g.GoalType == goalType, cancellationToken);
}
