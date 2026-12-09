namespace FocusFlow.BLL.DTOs.Community;

public record CreateChannelRequest(string Name, string Type, int? CategoryId, string? Topic);
