namespace FocusFlow.BLL.Services.Abstractions.Ai;

public interface IAiService
{
    Task<string?> AskAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default);
}
