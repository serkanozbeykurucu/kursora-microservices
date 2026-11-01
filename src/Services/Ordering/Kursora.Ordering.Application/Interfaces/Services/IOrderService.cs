using Kursora.Core.Requests;
using Kursora.Core.Responses;

namespace Kursora.Ordering.Application.Interfaces.Services;

public interface IOrderService
{
    Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default);

    Task<IServiceResponse> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
