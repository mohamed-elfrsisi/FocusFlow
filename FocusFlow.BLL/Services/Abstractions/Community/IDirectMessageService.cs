namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IDirectMessageService
{
    Task<IReadOnlyList<DirectConversationDto>> GetConversationsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DirectMessageDto>> GetMessagesAsync(string userId, string peerId, int? beforeId, int limit, CancellationToken cancellationToken = default);
    Task<DirectMessageDto> SendAsync(string userId, string peerId, SendDirectMessageRequest request, CancellationToken cancellationToken = default);
    Task MarkReadAsync(string userId, string peerId, CancellationToken cancellationToken = default);
}
