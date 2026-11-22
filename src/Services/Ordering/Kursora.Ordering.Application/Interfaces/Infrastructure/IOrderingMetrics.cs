namespace Kursora.Ordering.Application.Interfaces.Infrastructure;

public interface IOrderingMetrics
{
    void RecordOrderCompleted();

    void RecordPaymentFailed();
}
