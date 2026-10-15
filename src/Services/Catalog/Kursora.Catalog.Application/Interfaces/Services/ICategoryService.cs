using Kursora.Catalog.Application.Dtos.CategoryDtos;
using Kursora.Core.Requests;
using Kursora.Core.Responses;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ICategoryService
{
    Task<IServiceResponse> GetListAsync(PaginationRequestDto request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
