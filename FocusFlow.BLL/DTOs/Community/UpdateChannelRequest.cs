namespace FocusFlow.BLL.DTOs.Community;

public record UpdateChannelRequest(string? Name, string? Topic, int? CategoryId, bool? ClearCategory, int? Position);
