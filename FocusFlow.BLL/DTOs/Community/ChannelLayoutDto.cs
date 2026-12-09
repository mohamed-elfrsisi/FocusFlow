namespace FocusFlow.BLL.DTOs.Community;

public record ChannelLayoutDto(int TeamId, bool IsOwner, IReadOnlyList<ChannelCategoryDto> Categories, IReadOnlyList<ChannelDto> Uncategorized);
