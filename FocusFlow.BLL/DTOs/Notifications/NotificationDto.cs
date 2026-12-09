namespace FocusFlow.BLL.DTOs.Notifications;

public record NotificationDto(int NotificationId, string NotifType, string Message, int? ReferenceId, bool IsRead, DateTime CreatedAt);
