using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Ordering.Infrastructure.Repositories;

public class IdempotencyRecordRepository : GenericRepository<IdempotencyRecord>, IIdempotencyRecordRepository
{
    public IdempotencyRecordRepository(OrderingDbContext context) : base(context)
    {
    }

    public async Task<IdempotencyRecord?> GetByKeyAsync(Guid userId, string key, CancellationToken cancellationToken = default)
    {
        return await _dbSet.AsNoTracking().FirstOrDefaultAsync(record => record.UserId == userId && record.Key == key, cancellationToken);
    }
}
