namespace FocusFlow.BLL.DTOs.Community;

public record CreateChannelRequest(string Name, int? CategoryId, string? Topic);
