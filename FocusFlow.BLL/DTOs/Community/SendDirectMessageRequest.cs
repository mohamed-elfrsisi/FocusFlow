namespace FocusFlow.BLL.DTOs.Community;

public record SendDirectMessageRequest(string Content, string? AttachmentUrl = null, string? AttachmentName = null, string? AttachmentKind = null);
