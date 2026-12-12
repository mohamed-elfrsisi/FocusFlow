namespace FocusFlow.BLL.DTOs.Teams;

public record SendMessageRequest(string Content, string? AttachmentUrl = null, string? AttachmentName = null, string? AttachmentKind = null);
