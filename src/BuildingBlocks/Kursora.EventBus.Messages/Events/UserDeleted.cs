namespace Kursora.EventBus.Messages.Events;

public record UserDeleted(Guid UserId) : IntegrationBaseEvent;
