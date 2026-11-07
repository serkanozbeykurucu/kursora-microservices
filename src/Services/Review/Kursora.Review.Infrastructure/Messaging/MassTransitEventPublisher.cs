using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Interfaces.Infrastructure;
using MassTransit;

namespace Kursora.Review.Infrastructure.Messaging;

public class MassTransitEventPublisher : IEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;

    public MassTransitEventPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public async Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default) where TEvent : IntegrationBaseEvent
    {
        await _publishEndpoint.Publish(message, cancellationToken);
    }
}
