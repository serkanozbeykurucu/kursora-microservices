using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Core.Responses;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ICourseLookupService
{
    Task<IServiceResponse> LookupAsync(CourseLookupRequest request, CancellationToken cancellationToken = default);
}
