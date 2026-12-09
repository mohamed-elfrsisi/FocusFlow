namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IChannelMessageService
{
    Task<IReadOnlyList<ChannelMessageDto>> GetMessagesAsync(string userId, int teamId, int channelId, int? threadId, int? beforeId, int limit, CancellationToken cancellationToken = default);
    Task<ChannelMessageDto> SendAsync(string userId, int teamId, int channelId, int? threadId, SendChannelMessageRequest request, CancellationToken cancellationToken = default);
    Task<ChannelMessageDto> EditAsync(string userId, int teamId, int messageId, EditChannelMessageRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, int teamId, int messageId, CancellationToken cancellationToken = default);
}
