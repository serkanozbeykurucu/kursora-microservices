using Kursora.Ordering.Application.Dtos.PaymentDtos;

namespace Kursora.Ordering.Application.Interfaces.Infrastructure;

public interface IPaymentGateway
{
    Task<PaymentChargeResult> ChargeAsync(string cardNumber, decimal amount, CancellationToken cancellationToken = default);
}
