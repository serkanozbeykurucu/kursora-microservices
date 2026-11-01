using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Notification.Application.Interfaces.Services;
using MassTransit;

namespace Kursora.Notification.Infrastructure.Messaging.Consumers;

public class OrderCompletedConsumer : IConsumer<OrderCompleted>
{
    private readonly INotificationDispatchService _notificationDispatchService;

    public OrderCompletedConsumer(INotificationDispatchService notificationDispatchService)
    {
        _notificationDispatchService = notificationDispatchService;
    }

    public async Task Consume(ConsumeContext<OrderCompleted> context)
    {
        var response = await _notificationDispatchService.DispatchOrderCompletedAsync(context.Message, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
