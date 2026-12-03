namespace FocusFlow.BLL.Services.Abstraction;

public interface ITokenService
{
    string CreateSecureToken();
    string HashToken(string token);
}
