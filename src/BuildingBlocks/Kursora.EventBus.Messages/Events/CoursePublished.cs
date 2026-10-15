namespace Kursora.EventBus.Messages.Events;

public record CoursePublished(
    Guid CourseId,
    string Title,
    Guid InstructorId,
    string InstructorName,
    string InstructorEmail,
    decimal Price) : IntegrationBaseEvent;
