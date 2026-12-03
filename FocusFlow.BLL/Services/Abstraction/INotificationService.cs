namespace FocusFlow.BLL.Services.Abstraction;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default);
    Task MarkReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(int userId, CancellationToken cancellationToken = default);
    Task<NotificationDto> CreateAsync(int userId, string notifType, string message, int? referenceId, CancellationToken cancellationToken = default);
    Task NotifySessionStartedAsync(int teamId, string teamName, int sessionId, int starterId, string starterName, IReadOnlyList<int> memberIds, CancellationToken cancellationToken = default);
    Task NotifyJoinRequestAsync(int ownerId, int teamId, string teamName, string requesterName, CancellationToken cancellationToken = default);
    Task NotifyRequestDecisionAsync(int userId, int teamId, string teamName, bool accepted, CancellationToken cancellationToken = default);
}
