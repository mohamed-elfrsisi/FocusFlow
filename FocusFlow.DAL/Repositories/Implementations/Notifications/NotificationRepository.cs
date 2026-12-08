namespace FocusFlow.DAL.Repositories.Implementations.Notifications;

public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
{
    public NotificationRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<Notification>> GetForUserAsync(string userId, bool unreadOnly, int limit, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking().Where(n => n.UserId == userId);
        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        return query.OrderByDescending(n => n.CreatedAt).Take(Math.Clamp(limit, 1, 100)).ToListAsync(cancellationToken);
    }

    public Task<Notification?> GetOwnedAsync(string userId, int notificationId, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(n => n.UserId == userId && n.NotificationId == notificationId, cancellationToken);
}
