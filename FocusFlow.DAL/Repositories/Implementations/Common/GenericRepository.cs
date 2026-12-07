namespace FocusFlow.DAL.Repositories.Implementations.Common;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly FocusFlowDbContext Context;
    protected readonly DbSet<T> Set;

    public GenericRepository(FocusFlowDbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        => Set.FindAsync(new object[] { id }, cancellationToken).AsTask();

    public Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => Set.AsNoTracking().ToListAsync(cancellationToken);

    public Task<List<T>> FindAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AsNoTracking().Where(predicate).ToListAsync(cancellationToken);

    public Task<T?> FirstOrDefaultAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(predicate, cancellationToken);

    public Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AnyAsync(predicate, cancellationToken);

    public Task<int> CountAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.CountAsync(predicate, cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    public async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        => await Set.AddRangeAsync(entities, cancellationToken);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public void RemoveRange(IEnumerable<T> entities) => Set.RemoveRange(entities);

    public IQueryable<T> Query() => Set;
}
