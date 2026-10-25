using Kursora.Core.Responses;
using Kursora.Identity.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Identity.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly IdentityDbContext _context;

    public UnitOfWork(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<IServiceResponse> ExecuteInTransactionAsync(
        Func<CancellationToken, Task<IServiceResponse>> operation,
        CancellationToken cancellationToken = default)
    {
        var isAlreadyInTransaction = _context.Database.CurrentTransaction is not null;
        if (isAlreadyInTransaction)
        {
            return await operation(cancellationToken);
        }

        var executionStrategy = _context.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var operationResponse = await operation(cancellationToken);

            var isFailedResponse = (int)operationResponse.ResponseCode >= 400;
            if (isFailedResponse)
            {
                await transaction.RollbackAsync(cancellationToken);
                _context.ChangeTracker.Clear();
                return operationResponse;
            }

            await transaction.CommitAsync(cancellationToken);
            return operationResponse;
        });
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
