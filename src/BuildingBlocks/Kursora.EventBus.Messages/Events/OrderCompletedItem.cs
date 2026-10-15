namespace Kursora.EventBus.Messages.Events;

public record OrderCompletedItem(
    Guid CourseId,
    string Title,
    decimal Price,
    Guid InstructorId);
