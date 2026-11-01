using Kursora.Ordering.Domain.Entities;

namespace Kursora.Ordering.Application.Interfaces.Repositories;

public interface IOrderRepository : IGenericRepository<Order>
{
    Task<Order?> GetWithItemsAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<int> CountForYearAsync(int year, CancellationToken cancellationToken = default);
}
