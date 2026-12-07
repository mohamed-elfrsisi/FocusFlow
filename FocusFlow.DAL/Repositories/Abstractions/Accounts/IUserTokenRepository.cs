namespace FocusFlow.DAL.Repositories.Abstractions.Accounts;

public interface IUserTokenRepository : IGenericRepository<UserToken>
{
    Task<UserToken?> GetByHashAsync(string tokenHash, TokenType tokenType, CancellationToken cancellationToken = default);
}
