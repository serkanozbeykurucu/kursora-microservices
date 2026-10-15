using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Core.Requests;
using Kursora.Core.Responses;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ICourseService
{
    Task<IServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IServiceResponse> SearchAsync(CourseSearchRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> UpdateAsync(Guid id, UpdateCourseRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IServiceResponse> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
