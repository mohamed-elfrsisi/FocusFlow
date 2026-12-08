namespace FocusFlow.BLL.Mappers;

public static class NotificationMapper
{
    public static NotificationDto ToDto(Notification notification) => new(
        notification.NotificationId,
        notification.NotifType.ToString(),
        notification.Message,
        notification.ReferenceId,
        notification.IsRead,
        notification.CreatedAt);
}
