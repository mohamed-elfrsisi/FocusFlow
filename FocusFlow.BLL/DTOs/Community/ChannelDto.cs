namespace FocusFlow.BLL.DTOs.Community;

public record ChannelDto(int ChannelId, int TeamId, int? CategoryId, string Name, string? Topic, string Type, int Position);
