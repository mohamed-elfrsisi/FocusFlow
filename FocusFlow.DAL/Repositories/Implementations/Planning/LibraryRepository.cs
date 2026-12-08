namespace FocusFlow.DAL.Repositories.Implementations.Planning;

public class LibraryRepository : GenericRepository<LibraryItem>, ILibraryRepository
{
    public LibraryRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<LibraryItem>> GetForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking().Where(l => l.UserId == userId).OrderByDescending(l => l.UploadedAt).ToListAsync(cancellationToken);

    public Task<LibraryItem?> GetOwnedAsync(string userId, int itemId, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(l => l.UserId == userId && l.ItemId == itemId, cancellationToken);

    public Task<int> CountForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Set.CountAsync(l => l.UserId == userId, cancellationToken);
}
