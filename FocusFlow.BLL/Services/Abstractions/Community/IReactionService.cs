namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IReactionService
{
    Task<ReactionChangedDto> ToggleAsync(string userId, int teamId, int messageId, ToggleReactionRequest request, CancellationToken cancellationToken = default);
}
