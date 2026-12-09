namespace FocusFlow.BLL.DTOs.Administration.Moderation;

// ---------------------------------------------------------------------------
// Moderation: reports, warnings, bans, appeals
// ---------------------------------------------------------------------------

public record AdminMessageDto(
    int MessageId,
    int TeamId,
    string SenderId,
    string SenderName,
    string Content,
    DateTime SentAt,
    bool IsReported);
