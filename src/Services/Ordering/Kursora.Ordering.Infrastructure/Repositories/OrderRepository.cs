using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Ordering.Infrastructure.Repositories;

public class OrderRepository : GenericRepository<Order>, IOrderRepository
{
    public OrderRepository(OrderingDbContext context) : base(context)
    {
    }

    public async Task<Order?> GetWithItemsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken);
    }

    public async Task<int> CountForYearAsync(int year, CancellationToken cancellationToken = default)
    {
        var yearPrefix = $"KRS-{year}-";
        return await _dbSet.CountAsync(order => order.OrderNumber.StartsWith(yearPrefix), cancellationToken);
    }
}
