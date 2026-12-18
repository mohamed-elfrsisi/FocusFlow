namespace FocusFlow.BLL.DTOs.Community;

public record DirectMessageDto(
    int DirectMessageId,
    int ConversationId,
    string SenderId,
    string SenderName,
    string RecipientId,
    string Content,
    DateTime SentAt,
    DateTime? ReadAt,
    string? SenderAvatarUrl,
    DateTime? EditedAt,
    bool IsDeleted,
    IReadOnlyList<ReactionDto> Reactions,
    string? AttachmentUrl = null,
    string? AttachmentName = null,
    string? AttachmentKind = null);
