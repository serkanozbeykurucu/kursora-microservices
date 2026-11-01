using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.CartDtos;

namespace Kursora.Ordering.Application.Interfaces.Services;

public interface ICartService
{
    Task<IServiceResponse> GetAsync(CancellationToken cancellationToken = default);
    Task<IServiceResponse> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> RemoveItemAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task<IServiceResponse> ClearAsync(CancellationToken cancellationToken = default);
    Task<IServiceResponse> RemoveForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
