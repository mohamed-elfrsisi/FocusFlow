namespace FocusFlow.DAL.Repositories;

public class UserTokenRepository : GenericRepository<UserToken>, IUserTokenRepository
{
    public UserTokenRepository(Data.FocusFlowDbContext context) : base(context)
    {
    }

    public Task<UserToken?> GetByHashAsync(string tokenHash, TokenType tokenType, CancellationToken cancellationToken = default)
        => Set.Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.TokenType == tokenType, cancellationToken);
}
