using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.CheckoutDtos;

namespace Kursora.Ordering.Application.Interfaces.Services;

public interface ICheckoutService
{
    Task<IServiceResponse> CheckoutAsync(CheckoutRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);
}
