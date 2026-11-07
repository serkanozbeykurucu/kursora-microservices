using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Microsoft.Extensions.Logging;

namespace Kursora.Catalog.Application.Services;

public class CourseStatisticsService : ICourseStatisticsService
{
    private readonly ICourseRepository _courseRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CourseStatisticsService> _logger;

    public CourseStatisticsService(ICourseRepository courseRepository, ICacheService cacheService, ILogger<CourseStatisticsService> logger)
    {
        _courseRepository = courseRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IServiceResponse> IncrementEnrollmentsAsync(OrderCompleted message, CancellationToken cancellationToken = default)
    {
        var enrollmentIncrementsByCourseId = message.Items
            .GroupBy(item => item.CourseId)
            .ToDictionary(group => group.Key, group => group.Count());

        if (enrollmentIncrementsByCourseId.Count == 0)
        {
            return new Response(ResponseCode.Success, "No enrollments to increment.");
        }

        await _courseRepository.IncrementEnrollmentCountsAsync(enrollmentIncrementsByCourseId, cancellationToken);

        var cacheInvalidationTasks = enrollmentIncrementsByCourseId.Keys.Select(courseId => _cacheService.RemoveByTagAsync(CacheKeyConstants.CourseTag(courseId), cancellationToken)).ToList();
        cacheInvalidationTasks.Add(_cacheService.RemoveByTagAsync(CacheKeyConstants.CoursesTag, cancellationToken));
        await Task.WhenAll(cacheInvalidationTasks);

        _logger.LogInformation("Enrollment counts incremented. OrderId: {OrderId} CourseCount: {CourseCount}", message.OrderId, enrollmentIncrementsByCourseId.Count);

        return new Response(ResponseCode.Success, "Enrollment counts incremented.");
    }

    public async Task<IServiceResponse> ApplyRatingAsync(CourseRatingUpdated message, CancellationToken cancellationToken = default)
    {
        await _courseRepository.ApplyRatingAsync(message.CourseId, message.AverageRating, message.RatingCount, cancellationToken);

        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CourseTag(message.CourseId), cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CoursesTag, cancellationToken);

        _logger.LogInformation("Course rating applied. CourseId: {CourseId} AverageRating: {AverageRating} RatingCount: {RatingCount}", message.CourseId, message.AverageRating, message.RatingCount);

        return new Response(ResponseCode.Success, "Course rating applied.");
    }
}
