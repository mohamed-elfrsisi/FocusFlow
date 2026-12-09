namespace FocusFlow.BLL.DTOs.Accounts;

public record OAuthCallbackResult(AuthResponse Auth, string RedirectUrl);
