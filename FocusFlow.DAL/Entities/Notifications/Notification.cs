namespace FocusFlow.DAL.Entities.Notifications;

public class Notification
{
    public int NotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public NotificationType NotifType { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public bool IsEmailed { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
}
