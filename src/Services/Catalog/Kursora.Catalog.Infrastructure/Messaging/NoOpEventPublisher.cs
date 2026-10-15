using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.EventBus.Messages.Events;
using Microsoft.Extensions.Logging;

namespace Kursora.Catalog.Infrastructure.Messaging;

public class NoOpEventPublisher : IEventPublisher
{
    private readonly ILogger<NoOpEventPublisher> _logger;

    public NoOpEventPublisher(ILogger<NoOpEventPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default) where TEvent : IntegrationBaseEvent
    {
        _logger.LogDebug("No-op event publish until Phase 4 MassTransit wiring. EventType: {EventType}, EventId: {EventId}", typeof(TEvent).Name, message.Id);

        return Task.CompletedTask;
    }
}
