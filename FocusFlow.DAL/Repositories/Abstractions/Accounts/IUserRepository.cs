namespace FocusFlow.DAL.Repositories.Abstractions.Accounts;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    /// <summary>Active users whose name or nickname contains the term, case-insensitive.</summary>
    Task<List<User>> SearchAsync(string term, int take, CancellationToken cancellationToken = default);
}
