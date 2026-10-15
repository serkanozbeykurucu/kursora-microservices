using Kursora.EventBus.Messages.Events;

namespace Kursora.Catalog.Application.Interfaces.Infrastructure;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default) where TEvent : IntegrationBaseEvent;
}
