using Kursora.Ordering.Domain.Entities;

namespace Kursora.Ordering.Application.Interfaces.Repositories;

public interface ICartRepository : IGenericRepository<Cart>
{
    Task<Cart?> GetWithItemsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task ClearItemsAsync(Cart cart, CancellationToken cancellationToken = default);
}
