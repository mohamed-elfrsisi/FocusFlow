namespace FocusFlow.BLL.DTOs.Teams;

public record MessageDto(int MessageId, int TeamId, string SenderId, string SenderName, string Content, DateTime SentAt, string? AttachmentUrl = null, string? AttachmentName = null, string? AttachmentKind = null);
