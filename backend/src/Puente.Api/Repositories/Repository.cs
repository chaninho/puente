using Microsoft.EntityFrameworkCore;

namespace Puente.Api.Repositories;

public interface IRepository<T> where T : class
{
    IQueryable<T> Query();
    IQueryable<T> QueryNoTracking();
    Task<T?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}

public sealed class EfRepository<T>(Data.PuenteDbContext db) : IRepository<T> where T : class
{
    public IQueryable<T> Query() => db.Set<T>();
    public IQueryable<T> QueryNoTracking() => db.Set<T>().AsNoTracking();
    public Task<T?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Set<T>().FindAsync([id], cancellationToken).AsTask();
    public Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        db.Set<T>().AddAsync(entity, cancellationToken).AsTask();
    public Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) =>
        db.Set<T>().AddRangeAsync(entities, cancellationToken);
    public void Update(T entity) => db.Set<T>().Update(entity);
    public void Remove(T entity) => db.Set<T>().Remove(entity);
    public void RemoveRange(IEnumerable<T> entities) => db.Set<T>().RemoveRange(entities);
}
