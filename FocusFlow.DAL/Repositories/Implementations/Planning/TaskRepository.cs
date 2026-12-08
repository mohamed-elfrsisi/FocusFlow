namespace FocusFlow.DAL.Repositories.Implementations.Planning;

public class TaskRepository : GenericRepository<TaskItem>, ITaskRepository
{
    public TaskRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public async Task<List<TaskItem>> GetForUserAsync(string userId, DateOnly? date, string? status, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().Where(t => t.UserId == userId);
        if (date.HasValue)
        {
            query = query.Where(t => t.DueDate == date.Value);
        }

        query = status?.ToLowerInvariant() switch
        {
            "open" => query.Where(t => !t.IsDone),
            "done" => query.Where(t => t.IsDone),
            _ => query
        };

        return await query
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<TaskItem>> GetOpenDueAsync(string userId, DateOnly dueOnOrBefore, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Where(t => t.UserId == userId && !t.IsDone && t.DueDate <= dueOnOrBefore)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.DueDate)
            .ToListAsync(cancellationToken);

    public Task<TaskItem?> GetOwnedAsync(string userId, int taskId, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(t => t.UserId == userId && t.TaskId == taskId, cancellationToken);

    public Task<int> CountCompletedBetweenAsync(string userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
        => Set.CountAsync(t => t.UserId == userId && t.IsDone && t.CompletedAt >= fromUtc && t.CompletedAt < toUtc, cancellationToken);

    public Task<List<TaskItem>> GetCompletedBetweenAsync(string userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Where(t => t.UserId == userId && t.IsDone && t.CompletedAt >= fromUtc && t.CompletedAt < toUtc)
            .ToListAsync(cancellationToken);

    public Task<int> CountOpenAsync(string userId, CancellationToken cancellationToken = default)
        => Set.CountAsync(t => t.UserId == userId && !t.IsDone, cancellationToken);
}
