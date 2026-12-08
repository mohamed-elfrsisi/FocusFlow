namespace FocusFlow.DAL.Repositories.Implementations.Planning;

public class GoalRepository : GenericRepository<Goal>, IGoalRepository
{
    public GoalRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<Goal>> GetForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking().Where(g => g.UserId == userId).OrderBy(g => g.GoalType).ToListAsync(cancellationToken);

    public Task<Goal?> GetAsync(string userId, GoalType goalType, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(g => g.UserId == userId && g.GoalType == goalType, cancellationToken);
}
