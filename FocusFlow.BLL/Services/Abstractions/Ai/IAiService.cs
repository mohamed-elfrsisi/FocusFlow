namespace FocusFlow.BLL.Services.Abstractions.Ai;

public interface IAiService
{
    /// <param name="matchUserLanguage">When true the reply follows the language of the user text instead of the site language.</param>
    Task<string?> AskAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default, bool matchUserLanguage = false);
}
