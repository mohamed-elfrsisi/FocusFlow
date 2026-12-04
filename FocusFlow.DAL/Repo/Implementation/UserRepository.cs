namespace FocusFlow.DAL.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(Data.FocusFlowDbContext context) : base(context)
    {
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLower();
        return Set.FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, cancellationToken);
    }
}
