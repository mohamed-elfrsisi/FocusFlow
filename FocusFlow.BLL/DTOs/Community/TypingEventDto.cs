namespace FocusFlow.BLL.DTOs.Community;

public record TypingEventDto(int ChannelId, int? ThreadId, string UserId, string UserName);
