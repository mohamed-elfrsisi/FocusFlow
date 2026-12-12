namespace FocusFlow.BLL.DTOs.Community;

public record SendChannelMessageRequest(string Content, string? AttachmentUrl = null, string? AttachmentName = null, string? AttachmentKind = null);
