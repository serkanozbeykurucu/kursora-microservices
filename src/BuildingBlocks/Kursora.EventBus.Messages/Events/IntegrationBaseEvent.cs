namespace Kursora.EventBus.Messages.Events;

public abstract record IntegrationBaseEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
