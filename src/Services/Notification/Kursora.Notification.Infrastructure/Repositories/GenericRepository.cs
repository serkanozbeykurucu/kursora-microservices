using System.Linq.Expressions;
using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Domain.Abstract;
using Kursora.Notification.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Notification.Infrastructure.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class, IEntity, new()
{
    protected readonly NotificationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(NotificationDbContext context)
    {
        _context = context;
        _dbSet = _context.Set<T>();
    }

    public async Task<T?> GetAsync(Expression<Func<T, bool>> filter, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(filter, cancellationToken);
    }

    public async Task<List<T>> GetListAsync(Expression<Func<T, bool>>? filter = null, CancellationToken cancellationToken = default)
    {
        return filter is null ? await _dbSet.ToListAsync(cancellationToken) : await _dbSet.Where(filter).ToListAsync(cancellationToken);
    }

    public IQueryable<T> GetQueryable()
    {
        return _dbSet.AsQueryable();
    }

    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<List<T>> AddRangeAsync(List<T> entities, CancellationToken cancellationToken = default)
    {
        await _dbSet.AddRangeAsync(entities, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return entities;
    }

    public async Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        _dbSet.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task DeleteAsync(T entity, CancellationToken cancellationToken = default)
    {
        entity.IsDeleted = true;
        _dbSet.Update(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>>? filter = null, CancellationToken cancellationToken = default)
    {
        return filter is null ? await _dbSet.CountAsync(cancellationToken) : await _dbSet.Where(filter).CountAsync(cancellationToken);
    }
}
