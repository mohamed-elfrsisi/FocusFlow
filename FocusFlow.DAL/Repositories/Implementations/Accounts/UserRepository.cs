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

    public Task<List<User>> SearchAsync(string term, int take, CancellationToken cancellationToken = default)
    {
        var lowered = term.Trim().ToLower();
        return Set.AsNoTracking()
            .Where(u => u.IsActive &&
                        (u.FullName.ToLower().Contains(lowered) ||
                         (u.Nickname != null && u.Nickname.ToLower().Contains(lowered))))
            .OrderBy(u => u.Nickname == null)
            .ThenBy(u => u.Nickname)
            .ThenBy(u => u.FullName)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
