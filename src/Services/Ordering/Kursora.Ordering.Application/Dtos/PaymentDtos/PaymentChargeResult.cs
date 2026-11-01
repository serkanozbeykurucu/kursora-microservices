namespace Kursora.Ordering.Application.Dtos.PaymentDtos;

public class PaymentChargeResult
{
    public bool IsSuccessful { get; set; }
    public string? FailureReason { get; set; }
}
