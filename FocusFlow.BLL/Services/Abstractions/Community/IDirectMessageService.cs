namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IDirectMessageService
{
    Task<IReadOnlyList<DirectConversationDto>> GetConversationsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DirectMessageDto>> GetMessagesAsync(string userId, string peerId, int? beforeId, int limit, CancellationToken cancellationToken = default);
    Task<DirectMessageDto> SendAsync(string userId, string peerId, SendDirectMessageRequest request, CancellationToken cancellationToken = default);
    Task<DirectMessageDto> EditAsync(string userId, string peerId, int messageId, EditDirectMessageRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, string peerId, int messageId, CancellationToken cancellationToken = default);
    Task<DirectMessageDto> ToggleReactionAsync(string userId, string peerId, int messageId, ToggleReactionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetBlockedUserIdsAsync(string userId, CancellationToken cancellationToken = default);
    Task<DirectMessageBlockStateDto> GetBlockStateAsync(string userId, string peerId, CancellationToken cancellationToken = default);
    Task BlockUserAsync(string userId, string peerId, CancellationToken cancellationToken = default);
    Task UnblockUserAsync(string userId, string peerId, CancellationToken cancellationToken = default);
    Task MarkReadAsync(string userId, string peerId, CancellationToken cancellationToken = default);
}
