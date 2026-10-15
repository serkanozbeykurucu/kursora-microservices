namespace Kursora.EventBus.Messages.Events;

public record OrderPaymentFailed(
    Guid OrderId,
    string OrderNumber,
    Guid UserId,
    string UserEmail,
    string Reason) : IntegrationBaseEvent;
