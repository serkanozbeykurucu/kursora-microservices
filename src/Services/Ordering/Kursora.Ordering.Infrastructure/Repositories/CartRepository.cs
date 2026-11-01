using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Ordering.Infrastructure.Repositories;

public class CartRepository : GenericRepository<Cart>, ICartRepository
{
    public CartRepository(OrderingDbContext context) : base(context)
    {
    }

    public async Task<Cart?> GetWithItemsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Include(cart => cart.Items).FirstOrDefaultAsync(cart => cart.UserId == userId, cancellationToken);
    }

    public async Task ClearItemsAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        foreach (var cartItem in cart.Items)
        {
            cartItem.IsDeleted = true;
        }

        _dbSet.Update(cart);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
