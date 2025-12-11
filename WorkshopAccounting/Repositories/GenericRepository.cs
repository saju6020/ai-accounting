using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Data;

namespace WorkshopAccounting.Repositories;

public class GenericRepository<TEntity>(ApplicationDbContext context) : IGenericRepository<TEntity>
    where TEntity : class
{
    public async Task<TEntity?> GetByIdAsync(int id, params Expression<Func<TEntity, object>>[] includes)
    {
        IQueryable<TEntity> query = context.Set<TEntity>();
        query = ApplyIncludes(query, includes);
        return await query.FirstOrDefaultAsync(e => EF.Property<int>(e, "Id") == id);
    }

    public async Task<List<TEntity>> GetAllAsync(params Expression<Func<TEntity, object>>[] includes)
    {
        IQueryable<TEntity> query = context.Set<TEntity>();
        query = ApplyIncludes(query, includes);
        return await query.ToListAsync();
    }

    public IQueryable<TEntity> Query(params Expression<Func<TEntity, object>>[] includes)
    {
        IQueryable<TEntity> query = context.Set<TEntity>();
        return ApplyIncludes(query, includes);
    }

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate) =>
        context.Set<TEntity>().FirstOrDefaultAsync(predicate);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate) =>
        context.Set<TEntity>().AnyAsync(predicate);

    public Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate) =>
        context.Set<TEntity>().CountAsync(predicate);

    public void Add(TEntity entity)
    {
        context.Set<TEntity>().Add(entity);
    }

    public void AddRange(IEnumerable<TEntity> entities)
    {
        context.Set<TEntity>().AddRange(entities);
    }

    public void Update(TEntity entity)
    {
        context.Set<TEntity>().Update(entity);
    }

    public void UpdateRange(IEnumerable<TEntity> entities)
    {
        context.Set<TEntity>().UpdateRange(entities);
    }

    public void Remove(TEntity entity)
    {
        context.Set<TEntity>().Remove(entity);
    }

    public void RemoveRange(IEnumerable<TEntity> entities)
    {
        context.Set<TEntity>().RemoveRange(entities);
    }

    public Task<int> SaveChangesAsync() => context.SaveChangesAsync();

    private static IQueryable<TEntity> ApplyIncludes(
        IQueryable<TEntity> query,
        params Expression<Func<TEntity, object>>[] includes)
    {
        return includes.Aggregate(query, (current, include) => current.Include(include));
    }
}
