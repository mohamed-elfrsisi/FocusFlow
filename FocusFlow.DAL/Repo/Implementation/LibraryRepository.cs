namespace FocusFlow.DAL.Repositories;

public class LibraryRepository : GenericRepository<LibraryItem>, ILibraryRepository
{
    public LibraryRepository(Data.FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<LibraryItem>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking().Where(l => l.UserId == userId).OrderByDescending(l => l.UploadedAt).ToListAsync(cancellationToken);

    public Task<LibraryItem?> GetOwnedAsync(int userId, int itemId, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(l => l.UserId == userId && l.ItemId == itemId, cancellationToken);

    public Task<int> CountForUserAsync(int userId, CancellationToken cancellationToken = default)
        => Set.CountAsync(l => l.UserId == userId, cancellationToken);
}
