namespace FocusFlow.DAL.Repositories.Abstractions.Planning;

public interface ILibraryRepository : IGenericRepository<LibraryItem>
{
    Task<List<LibraryItem>> GetForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<LibraryItem?> GetOwnedAsync(string userId, int itemId, CancellationToken cancellationToken = default);
    Task<int> CountForUserAsync(string userId, CancellationToken cancellationToken = default);
}
