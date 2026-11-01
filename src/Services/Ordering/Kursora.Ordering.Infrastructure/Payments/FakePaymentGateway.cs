using Kursora.Ordering.Application.Dtos.PaymentDtos;
using Kursora.Ordering.Application.Interfaces.Infrastructure;
using Kursora.Ordering.Application.Settings;
using Microsoft.Extensions.Options;

namespace Kursora.Ordering.Infrastructure.Payments;

public class FakePaymentGateway : IPaymentGateway
{
    private readonly IOptionsMonitor<PaymentSettings> _paymentSettings;

    public FakePaymentGateway(IOptionsMonitor<PaymentSettings> paymentSettings)
    {
        _paymentSettings = paymentSettings;
    }

    public Task<PaymentChargeResult> ChargeAsync(string cardNumber, decimal amount, CancellationToken cancellationToken = default)
    {
        if (amount == 0m)
        {
            return Task.FromResult(new PaymentChargeResult { IsSuccessful = true });
        }

        var endsWithFailureDigits = cardNumber.EndsWith("0000", StringComparison.Ordinal);
        if (endsWithFailureDigits)
        {
            return Task.FromResult(new PaymentChargeResult
            {
                IsSuccessful = false,
                FailureReason = "Card was declined."
            });
        }

        var failureRate = _paymentSettings.CurrentValue.FailureRate;
        var shouldFailRandomly = failureRate > 0 && Random.Shared.NextDouble() < failureRate;
        if (shouldFailRandomly)
        {
            return Task.FromResult(new PaymentChargeResult
            {
                IsSuccessful = false,
                FailureReason = "Payment provider declined the charge."
            });
        }

        return Task.FromResult(new PaymentChargeResult { IsSuccessful = true });
    }
}
