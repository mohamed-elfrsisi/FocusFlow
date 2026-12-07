namespace FocusFlow.DAL.Repositories.Implementations.Accounts;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLower();
        return Set.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken);
    }
}
