using Kursora.EventBus.Messages.Events;

namespace Kursora.Review.Application.Interfaces.Infrastructure;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent message, CancellationToken cancellationToken = default) where TEvent : IntegrationBaseEvent;
}
