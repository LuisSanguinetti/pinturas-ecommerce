using System.Linq.Expressions;

namespace Backend.DataAccess.Repositories;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync();

    // Re-reads an already-tracked entity from the database, discarding any
    // unsaved in-memory changes — used to retry after a concurrency conflict
    // (see Backend.DataAccess's xmin-based concurrency token on Inventory).
    Task ReloadAsync(T entity);
}
