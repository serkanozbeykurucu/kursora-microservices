using System.Diagnostics.Metrics;
using Kursora.Ordering.Application.Interfaces.Infrastructure;

namespace Kursora.Ordering.Infrastructure.Metrics;

public sealed class OrderingMetrics : IOrderingMetrics
{
    public const string MeterName = "Kursora.Ordering";

    private readonly Counter<long> _ordersCompleted;
    private readonly Counter<long> _paymentFailed;

    public OrderingMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _ordersCompleted = meter.CreateCounter<long>("kursora.orders.completed");
        _paymentFailed = meter.CreateCounter<long>("kursora.orders.payment_failed");
    }

    public void RecordOrderCompleted()
    {
        _ordersCompleted.Add(1);
    }

    public void RecordPaymentFailed()
    {
        _paymentFailed.Add(1);
    }
}
