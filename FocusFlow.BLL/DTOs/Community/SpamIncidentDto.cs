namespace FocusFlow.BLL.DTOs.Community;

public record SpamIncidentDto(int IncidentId, int? ChannelId, string UserId, string UserName, string Reason, string Action, string ContentSample, DateTime CreatedAt);
