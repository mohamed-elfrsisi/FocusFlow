namespace FocusFlow.BLL.ViewModels;

public record NotificationDto(int NotificationId, string NotifType, string Message, int? ReferenceId, bool IsRead, DateTime CreatedAt);
