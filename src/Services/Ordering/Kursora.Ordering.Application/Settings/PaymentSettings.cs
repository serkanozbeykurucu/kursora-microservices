namespace Kursora.Ordering.Application.Settings;

public class PaymentSettings
{
    public const string SectionName = "Payment";

    public double FailureRate { get; set; }
}
