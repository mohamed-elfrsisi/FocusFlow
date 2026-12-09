namespace FocusFlow.DAL.Repositories.Abstractions.Notifications;

public interface INotificationRepository : IGenericRepository<Notification>
{
    Task<List<Notification>> GetForUserAsync(string userId, bool unreadOnly, int limit, CancellationToken cancellationToken = default);
    Task<Notification?> GetOwnedAsync(string userId, int notificationId, CancellationToken cancellationToken = default);
}
