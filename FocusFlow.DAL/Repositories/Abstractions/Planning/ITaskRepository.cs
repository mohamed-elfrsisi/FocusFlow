namespace FocusFlow.DAL.Repositories.Abstractions.Planning;

public interface ITaskRepository : IGenericRepository<TaskItem>
{
    Task<List<TaskItem>> GetForUserAsync(string userId, DateOnly? date, string? status, CancellationToken cancellationToken = default);
    Task<List<TaskItem>> GetOpenDueAsync(string userId, DateOnly dueOnOrBefore, CancellationToken cancellationToken = default);
    Task<TaskItem?> GetOwnedAsync(string userId, int taskId, CancellationToken cancellationToken = default);
    Task<int> CountCompletedBetweenAsync(string userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<List<TaskItem>> GetCompletedBetweenAsync(string userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<int> CountOpenAsync(string userId, CancellationToken cancellationToken = default);
}
