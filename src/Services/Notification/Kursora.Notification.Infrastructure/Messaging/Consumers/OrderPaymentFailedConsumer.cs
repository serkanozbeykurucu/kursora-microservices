using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Notification.Application.Interfaces.Services;
using MassTransit;

namespace Kursora.Notification.Infrastructure.Messaging.Consumers;

public class OrderPaymentFailedConsumer : IConsumer<OrderPaymentFailed>
{
    private readonly INotificationDispatchService _notificationDispatchService;

    public OrderPaymentFailedConsumer(INotificationDispatchService notificationDispatchService)
    {
        _notificationDispatchService = notificationDispatchService;
    }

    public async Task Consume(ConsumeContext<OrderPaymentFailed> context)
    {
        var response = await _notificationDispatchService.DispatchOrderPaymentFailedAsync(context.Message, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
