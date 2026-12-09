namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IChannelService
{
    Task<ChannelLayoutDto> GetLayoutAsync(string userId, int teamId, CancellationToken cancellationToken = default);
    Task<ChannelCategoryDto> CreateCategoryAsync(string userId, int teamId, CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<ChannelCategoryDto> RenameCategoryAsync(string userId, int teamId, int categoryId, RenameCategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteCategoryAsync(string userId, int teamId, int categoryId, CancellationToken cancellationToken = default);
    Task<ChannelDto> CreateChannelAsync(string userId, int teamId, CreateChannelRequest request, CancellationToken cancellationToken = default);
    Task<ChannelDto> UpdateChannelAsync(string userId, int teamId, int channelId, UpdateChannelRequest request, CancellationToken cancellationToken = default);
    Task DeleteChannelAsync(string userId, int teamId, int channelId, CancellationToken cancellationToken = default);
    Task<ChannelDto> EnsureVoiceChannelAccessAsync(string userId, int teamId, int channelId, CancellationToken cancellationToken = default);
}
