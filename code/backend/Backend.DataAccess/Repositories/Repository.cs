using System.Linq.Expressions;
using Backend.DataAccess.Context;
using Microsoft.EntityFrameworkCore;

namespace Backend.DataAccess.Repositories;

public class Repository<T>(AppDbContext context) : IRepository<T> where T : class
{
    private readonly DbSet<T> _dbSet = context.Set<T>();

    public async Task<T?> GetByIdAsync(Guid id) => await _dbSet.FindAsync(id);

    public async Task<IReadOnlyList<T>> GetAllAsync() => await _dbSet.ToListAsync();

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => await _dbSet.Where(predicate).ToListAsync();

    public async Task<(IReadOnlyList<T> Items, int Total)> GetPagedAsync<TKey>(
        Expression<Func<T, bool>>? predicate,
        Expression<Func<T, TKey>> orderBy,
        int page,
        int pageSize,
        bool descending = false)
    {
        IQueryable<T> query = _dbSet;
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        var total = await query.CountAsync();
        var ordered = descending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public void Update(T entity) => _dbSet.Update(entity);

    public void Remove(T entity) => _dbSet.Remove(entity);

    public async Task<int> DeleteWhereAsync(Expression<Func<T, bool>> predicate)
    {
        if (context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            var entities = await _dbSet.Where(predicate).ToListAsync();
            _dbSet.RemoveRange(entities);
            await context.SaveChangesAsync();
            return entities.Count;
        }

        return await _dbSet.Where(predicate).ExecuteDeleteAsync();
    }

    public async Task<int> SaveChangesAsync() => await context.SaveChangesAsync();

    public async Task ReloadAsync(T entity) => await context.Entry(entity).ReloadAsync();
}
