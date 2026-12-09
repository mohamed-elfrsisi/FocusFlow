namespace FocusFlow.BLL.DTOs.Community;

public record ChannelCategoryDto(int CategoryId, int TeamId, string Name, int Position, IReadOnlyList<ChannelDto> Channels);
