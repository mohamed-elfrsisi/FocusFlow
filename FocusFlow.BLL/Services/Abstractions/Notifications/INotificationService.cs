namespace FocusFlow.BLL.Services.Abstractions.Notifications;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(string userId, bool unreadOnly, CancellationToken cancellationToken = default);
    Task MarkReadAsync(string userId, int notificationId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(string userId, CancellationToken cancellationToken = default);
    Task<NotificationDto> CreateAsync(string userId, string notifType, string message, int? referenceId, CancellationToken cancellationToken = default);
    Task NotifySessionStartedAsync(int teamId, string teamName, int sessionId, string starterId, string starterName, IReadOnlyList<string> memberIds, CancellationToken cancellationToken = default);
    Task NotifyJoinRequestAsync(string ownerId, int teamId, string teamName, string requesterName, CancellationToken cancellationToken = default);
    Task NotifyRequestDecisionAsync(string userId, int teamId, string teamName, bool accepted, CancellationToken cancellationToken = default);
    Task NotifyTaskAssignedAsync(string assigneeId, string assignerName, string teamName, string taskTitle, int teamId, CancellationToken cancellationToken = default);
}
