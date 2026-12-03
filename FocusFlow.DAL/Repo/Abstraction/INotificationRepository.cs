namespace FocusFlow.DAL.Repositories;

public interface INotificationRepository : IGenericRepository<Notification>
{
    Task<List<Notification>> GetForUserAsync(int userId, bool unreadOnly, int limit, CancellationToken cancellationToken = default);
    Task<Notification?> GetOwnedAsync(int userId, int notificationId, CancellationToken cancellationToken = default);
}
