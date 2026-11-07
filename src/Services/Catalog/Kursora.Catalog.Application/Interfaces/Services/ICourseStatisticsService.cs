using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;

namespace Kursora.Catalog.Application.Interfaces.Services;

public interface ICourseStatisticsService
{
    Task<IServiceResponse> IncrementEnrollmentsAsync(OrderCompleted message, CancellationToken cancellationToken = default);
    Task<IServiceResponse> ApplyRatingAsync(CourseRatingUpdated message, CancellationToken cancellationToken = default);
}
