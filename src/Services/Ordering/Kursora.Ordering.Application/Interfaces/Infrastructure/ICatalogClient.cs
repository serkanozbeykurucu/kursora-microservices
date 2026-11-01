using Kursora.Core.Responses;

namespace Kursora.Ordering.Application.Interfaces.Infrastructure;

public interface ICatalogClient
{
    Task<IServiceResponse> LookupCoursesAsync(List<Guid> courseIds, CancellationToken cancellationToken = default);
}
