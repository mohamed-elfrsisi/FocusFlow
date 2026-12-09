namespace FocusFlow.BLL.DTOs.Community;

public record ThreadDto(int ThreadId, int ChannelId, int RootMessageId, string Title, string CreatedById, string CreatedByName, DateTime CreatedAt, DateTime LastActivityAt, int ReplyCount, bool IsArchived);
