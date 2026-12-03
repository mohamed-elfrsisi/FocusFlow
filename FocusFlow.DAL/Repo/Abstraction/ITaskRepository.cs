namespace FocusFlow.DAL.Repositories;

public interface ITaskRepository : IGenericRepository<TaskItem>
{
    Task<List<TaskItem>> GetForUserAsync(int userId, DateOnly? date, string? status, CancellationToken cancellationToken = default);
    Task<List<TaskItem>> GetOpenDueAsync(int userId, DateOnly dueOnOrBefore, CancellationToken cancellationToken = default);
    Task<TaskItem?> GetOwnedAsync(int userId, int taskId, CancellationToken cancellationToken = default);
    Task<int> CountCompletedBetweenAsync(int userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<List<TaskItem>> GetCompletedBetweenAsync(int userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<int> CountOpenAsync(int userId, CancellationToken cancellationToken = default);
}
