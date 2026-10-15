namespace Kursora.EventBus.Messages.Events;

public record UserRegistered(
    Guid UserId,
    string Email,
    string FullName,
    string Role) : IntegrationBaseEvent;
