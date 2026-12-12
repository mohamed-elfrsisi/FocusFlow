namespace FocusFlow.BLL.DTOs.Community;

public record ChannelMessageDto(int MessageId, int ChannelId, int? ThreadId, string SenderId, string SenderName, string? SenderAvatarUrl, string Content, DateTime CreatedAt, DateTime? EditedAt, bool IsDeleted, IReadOnlyList<ReactionDto> Reactions, int? StartedThreadId, int ThreadReplyCount, string? AttachmentUrl = null, string? AttachmentName = null, string? AttachmentKind = null);
