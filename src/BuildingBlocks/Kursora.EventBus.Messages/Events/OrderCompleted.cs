namespace Kursora.EventBus.Messages.Events;

public record OrderCompleted(
    Guid OrderId,
    string OrderNumber,
    Guid UserId,
    string UserEmail,
    string UserFullName,
    List<OrderCompletedItem> Items,
    decimal TotalAmount) : IntegrationBaseEvent;
