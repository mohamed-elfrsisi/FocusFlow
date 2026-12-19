namespace FocusFlow.BLL.Services.Abstractions.Ai;

public interface ILibraryChatService
{
    /// <summary>Answers a question about one library file (explain, summarize, quiz...). Null when the AI is unavailable.</summary>
    Task<AiLibraryChatDto?> AskAsync(string userId, int itemId, AiLibraryChatRequest request, CancellationToken cancellationToken = default);
}
