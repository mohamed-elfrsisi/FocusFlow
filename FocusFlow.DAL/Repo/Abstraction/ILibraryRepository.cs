namespace FocusFlow.DAL.Repositories;

public interface ILibraryRepository : IGenericRepository<LibraryItem>
{
    Task<List<LibraryItem>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<LibraryItem?> GetOwnedAsync(int userId, int itemId, CancellationToken cancellationToken = default);
    Task<int> CountForUserAsync(int userId, CancellationToken cancellationToken = default);
}
