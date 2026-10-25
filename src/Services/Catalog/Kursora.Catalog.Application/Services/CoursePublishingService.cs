using AutoMapper;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Microsoft.Extensions.Logging;

namespace Kursora.Catalog.Application.Services;

public class CoursePublishingService : ICoursePublishingService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ICacheService _cacheService;
    private readonly IMapper _mapper;
    private readonly ILogger<CoursePublishingService> _logger;
    private readonly UserUtility _userUtility;

    public CoursePublishingService(
        ICourseRepository courseRepository,
        IEventPublisher eventPublisher,
        ICacheService cacheService,
        IMapper mapper,
        ILogger<CoursePublishingService> logger,
        UserUtility userUtility)
    {
        _courseRepository = courseRepository;
        _eventPublisher = eventPublisher;
        _cacheService = cacheService;
        _mapper = mapper;
        _logger = logger;
        _userUtility = userUtility;
    }

    public async Task<IServiceResponse> PublishAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var courseToPublish = await _courseRepository.GetWithCurriculumAsync(id, cancellationToken);
        if (courseToPublish is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        if (courseToPublish.InstructorId != _userUtility.GetUserId())
        {
            return new Response(ResponseCode.Forbidden, "Access denied.");
        }

        if (courseToPublish.Status != CourseStatus.Draft)
        {
            return new Response(ResponseCode.UnprocessableEntity, "Only draft courses can be published.");
        }

        var hasEmptySection = courseToPublish.Sections.Count == 0 || courseToPublish.Sections.Any(section => section.Lessons.Count == 0);

        if (hasEmptySection)
        {
            return new Response(ResponseCode.UnprocessableEntity, "Every course needs at least one section with one lesson.");
        }

        courseToPublish.Status = CourseStatus.Published;
        courseToPublish.PublishedAt = DateTime.UtcNow;

        await _eventPublisher.PublishAsync(
            new CoursePublished(
                courseToPublish.Id,
                courseToPublish.Title,
                courseToPublish.InstructorId,
                courseToPublish.InstructorName,
                _userUtility.GetUserEmail() ?? string.Empty,
                courseToPublish.Price),
            cancellationToken);

        await _courseRepository.UpdateAsync(courseToPublish, cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CourseTag(courseToPublish.Id), cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CoursesTag, cancellationToken);

        _logger.LogInformation("Course published. CourseId: {CourseId}", courseToPublish.Id);

        return new Response<CourseDetailDto>(ResponseCode.Success, _mapper.Map<CourseDetailDto>(courseToPublish), "Course published.");
    }
}
