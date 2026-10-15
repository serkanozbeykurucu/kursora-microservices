using Kursora.Catalog.Application.Dtos.SectionDtos;
using Kursora.Core.Responses;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ISectionService
{
    Task<IServiceResponse> CreateAsync(Guid courseId, CreateSectionRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> UpdateAsync(Guid courseId, Guid id, UpdateSectionRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> DeleteAsync(Guid courseId, Guid id, CancellationToken cancellationToken = default);
}
