using Kursora.Core.Requests;
using Kursora.Core.Responses;

namespace Kursora.Ordering.Application.Interfaces.Services;

public interface IEnrollmentService
{
    Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default);

    Task<IServiceResponse> CheckAsync(Guid courseId, CancellationToken cancellationToken = default);
}
