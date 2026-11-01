using Kursora.Ordering.Domain.Entities;

namespace Kursora.Ordering.Application.Interfaces.Repositories;

public interface IIdempotencyRecordRepository : IGenericRepository<IdempotencyRecord>
{
    Task<IdempotencyRecord?> GetByKeyAsync(Guid userId, string key, CancellationToken cancellationToken = default);
}
