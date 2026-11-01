using Kursora.Core.Responses;

namespace Kursora.Ordering.Application.Interfaces.Repositories;

public interface IUnitOfWork
{
    Task<IServiceResponse> ExecuteInTransactionAsync(Func<CancellationToken, Task<IServiceResponse>> operation, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
