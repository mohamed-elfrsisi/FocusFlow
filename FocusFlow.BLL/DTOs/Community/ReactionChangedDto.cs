namespace FocusFlow.BLL.DTOs.Community;

public record ReactionChangedDto(int MessageId, int ChannelId, int? ThreadId, IReadOnlyList<ReactionDto> Reactions);
