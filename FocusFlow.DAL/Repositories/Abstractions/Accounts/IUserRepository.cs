namespace FocusFlow.DAL.Repositories.Abstractions.Accounts;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
