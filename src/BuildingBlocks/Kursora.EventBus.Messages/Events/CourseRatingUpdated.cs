namespace Kursora.EventBus.Messages.Events;

public record CourseRatingUpdated(
    Guid CourseId,
    decimal AverageRating,
    int RatingCount) : IntegrationBaseEvent;
