using Kursora.Catalog.Application.Dtos.LessonDtos;
using Kursora.Core.Responses;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ILessonService
{
    Task<IServiceResponse> CreateAsync(
        Guid courseId,
        Guid sectionId,
        CreateLessonRequest request,
        CancellationToken cancellationToken = default);

    Task<IServiceResponse> UpdateAsync(
        Guid courseId,
        Guid sectionId,
        Guid id,
        UpdateLessonRequest request,
        CancellationToken cancellationToken = default);

    Task<IServiceResponse> DeleteAsync(
        Guid courseId,
        Guid sectionId,
        Guid id,
        CancellationToken cancellationToken = default);
}
