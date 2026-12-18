using FocusFlow.BLL.Localization;

namespace FocusFlow.BLL.Services.Implementations.Notifications;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IRealtimeNotifier _notifier;
    private readonly IEmailQueue _emailQueue;
    private readonly AppOptions _options;
    private readonly ILogger<NotificationService> Logger;

    public NotificationService(
        IUnitOfWork uow,
        IClock clock,
        IRealtimeNotifier notifier,
        IEmailQueue emailQueue,
        IOptions<AppOptions> options,
        ILogger<NotificationService> logger)
    {
        _uow = uow;
        _clock = clock;
        _notifier = notifier;
        _emailQueue = emailQueue;
        _options = options.Value;
        Logger = logger;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(string userId, bool unreadOnly, CancellationToken cancellationToken = default)
    {
        try
        {
            var notifications = await _uow.Notifications.GetForUserAsync(userId, unreadOnly, 50, cancellationToken);
            return notifications.Select(NotificationMapper.ToDto).ToList();
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task MarkReadAsync(string userId, int notificationId, CancellationToken cancellationToken = default)
    {
        try
        {
            var notification = await _uow.Notifications.GetOwnedAsync(userId, notificationId, cancellationToken)
                ?? throw new NotFoundException("Notification not found.");
            notification.IsRead = true;
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task MarkAllReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var notifications = await _uow.Notifications.FindAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
            if (notifications.Count == 0)
            {
                return;
            }

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
                _uow.Notifications.Update(notification);
            }

            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Tells a member the owner handed him a task, so the assignment reaches him
    /// even when the team room is not open.
    /// </summary>
    public async Task NotifyTaskAssignedAsync(string assigneeId, string assignerName, string teamName, string taskTitle, int teamId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var notification = new Notification
            {
                UserId = assigneeId,
                NotifType = NotificationType.TaskAssigned,
                Message = CultureText.T(
                    $"{assignerName} assigned you \"{taskTitle}\" in {teamName}.",
                    $"أسند لك {assignerName} مهمة \"{taskTitle}\" في {teamName}."),
                ReferenceId = teamId,
                IsRead = false,
                IsEmailed = false,
                CreatedAt = _clock.UtcNow
            };
            notification.Message = notification.Message.Length > 300 ? notification.Message[..300] : notification.Message;
            await _uow.Notifications.AddAsync(notification, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            await PushAsync(assigneeId, notification, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<NotificationDto> CreateAsync(string userId, string notifType, string message, int? referenceId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!Enum.TryParse<NotificationType>(notifType, true, out var type) || !Enum.IsDefined(type))
            {
                throw new ValidationException("Unknown notification type.", new { field = "notifType" });
            }

            var notification = new Notification
            {
                UserId = userId,
                NotifType = type,
                Message = message.Length > 300 ? message[..300] : message,
                ReferenceId = referenceId,
                IsRead = false,
                IsEmailed = false,
                CreatedAt = _clock.UtcNow
            };
            await _uow.Notifications.AddAsync(notification, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            await PushAsync(userId, notification, cancellationToken);
            return NotificationMapper.ToDto(notification);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task NotifySessionStartedAsync(int teamId, string teamName, int sessionId, string starterId, string starterName,
        IReadOnlyList<string> memberIds, CancellationToken cancellationToken = default)
    {
        try
        {
            var recipientIds = memberIds.Where(id => id != starterId).Distinct().ToList();
            if (recipientIds.Count == 0)
            {
                return;
            }

            var users = await _uow.Users.FindAsync(u => recipientIds.Contains(u.UserId), cancellationToken);
            var link = $"{_options.BaseUrl.TrimEnd('/')}/session-room.html?sessionId={sessionId}";
            var notifications = new List<Notification>();

            foreach (var user in users)
            {
                var emailed = false;
                if (user.EmailNotificationsEnabled)
                {
                    emailed = _emailQueue.Enqueue(new EmailJob(
                        user.Email,
                        $"{starterName} started a Focus Flow session",
                        EmailTemplates.SessionStarted(user.FullName, starterName, teamName, link)));
                }

                notifications.Add(new Notification
                {
                    UserId = user.UserId,
                    NotifType = NotificationType.SessionStarted,
                    Message = $"{starterName} started a session in {teamName}.",
                    ReferenceId = sessionId,
                    IsRead = false,
                    IsEmailed = emailed,
                    CreatedAt = _clock.UtcNow
                });
            }

            await _uow.Notifications.AddRangeAsync(notifications, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            foreach (var notification in notifications)
            {
                await PushAsync(notification.UserId, notification, cancellationToken);
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task NotifyJoinRequestAsync(string ownerId, int teamId, string teamName, string requesterName, CancellationToken cancellationToken = default)
    {
        try
        {
            var notification = new Notification
            {
                UserId = ownerId,
                NotifType = NotificationType.JoinRequest,
                Message = $"{requesterName} requested to join {teamName}.",
                ReferenceId = teamId,
                IsRead = false,
                IsEmailed = false,
                CreatedAt = _clock.UtcNow
            };
            await _uow.Notifications.AddAsync(notification, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            await PushAsync(ownerId, notification, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task NotifyRequestDecisionAsync(string userId, int teamId, string teamName, bool accepted, CancellationToken cancellationToken = default)
    {
        try
        {
            var notification = new Notification
            {
                UserId = userId,
                NotifType = accepted ? NotificationType.RequestAccepted : NotificationType.RequestRejected,
                Message = accepted
                    ? $"Your request to join {teamName} was accepted."
                    : $"Your request to join {teamName} was rejected.",
                ReferenceId = teamId,
                IsRead = false,
                IsEmailed = false,
                CreatedAt = _clock.UtcNow
            };
            await _uow.Notifications.AddAsync(notification, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            await PushAsync(userId, notification, cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private async Task PushAsync(string userId, Notification notification, CancellationToken cancellationToken)
    {
        try
        {
            await _notifier.NotifyNotificationAsync(userId, NotificationMapper.ToDto(notification), cancellationToken);
        }
        catch (System.Exception ex)
        {
            Logger.LogWarning(ex, "Could not push notification {NotificationId} in real time.", notification.NotificationId);
        }
    }
}
