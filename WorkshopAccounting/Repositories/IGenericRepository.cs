using System.Linq.Expressions;

namespace WorkshopAccounting.Repositories;

public interface IGenericRepository<TEntity> where TEntity : class
{
    Task<TEntity?> GetByIdAsync(int id, params Expression<Func<TEntity, object>>[] includes);
    Task<List<TEntity>> GetAllAsync(params Expression<Func<TEntity, object>>[] includes);
    IQueryable<TEntity> Query(params Expression<Func<TEntity, object>>[] includes);
    
    // Additional query methods
    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate);
    Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate);
    
    // Add methods (synchronous - EF Core doesn't support async Add)
    void Add(TEntity entity);
    void AddRange(IEnumerable<TEntity> entities);
    
    // Update methods
    void Update(TEntity entity);
    void UpdateRange(IEnumerable<TEntity> entities);
    
    // Remove methods
    void Remove(TEntity entity);
    void RemoveRange(IEnumerable<TEntity> entities);
    
    Task<int> SaveChangesAsync();
}
