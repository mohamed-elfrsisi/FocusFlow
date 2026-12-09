namespace FocusFlow.BLL.Services.Abstractions.Accounts;

public interface ITokenService
{
    string CreateSecureToken();
    string HashToken(string token);
}
