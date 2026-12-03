namespace FocusFlow.BLL.Services.Abstraction;

public interface IOAuthService
{
    string BuildAuthorizationUrl(string provider, string? returnUrl = null);
    Task<OAuthCallbackResult> HandleCallbackAsync(string provider, string code, string? state, CancellationToken cancellationToken = default);
    string BuildErrorRedirect(string message);
}
