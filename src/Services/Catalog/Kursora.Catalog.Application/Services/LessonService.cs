using AutoMapper;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Dtos.LessonDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Application.Validators;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;

namespace Kursora.Catalog.Application.Services;

public class LessonService : ILessonService
{
    private readonly IGenericRepository<Lesson> _lessonRepository;
    private readonly IGenericRepository<Section> _sectionRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly ICacheService _cacheService;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;

    public LessonService(
        IGenericRepository<Lesson> lessonRepository,
        IGenericRepository<Section> sectionRepository,
        ICourseRepository courseRepository,
        ICacheService cacheService,
        IMapper mapper,
        UserUtility userUtility)
    {
        _lessonRepository = lessonRepository;
        _sectionRepository = sectionRepository;
        _courseRepository = courseRepository;
        _cacheService = cacheService;
        _mapper = mapper;
        _userUtility = userUtility;
    }

    public async Task<IServiceResponse> CreateAsync(Guid courseId, Guid sectionId, CreateLessonRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new CreateLessonRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var ownershipResponse = await EnsureSectionOwnedAsync(courseId, sectionId, cancellationToken);
        if (ownershipResponse is not null)
        {
            return ownershipResponse;
        }

        var lesson = _mapper.Map<Lesson>(request);
        lesson.SectionId = sectionId;

        await _lessonRepository.AddAsync(lesson, cancellationToken);
        await InvalidateCourseCachesAsync(courseId, cancellationToken);

        return new Response<LessonDto>(ResponseCode.Created, _mapper.Map<LessonDto>(lesson), "Lesson created.");
    }

    public async Task<IServiceResponse> UpdateAsync(Guid courseId, Guid sectionId, Guid id, UpdateLessonRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new UpdateLessonRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var ownershipResponse = await EnsureSectionOwnedAsync(courseId, sectionId, cancellationToken);
        if (ownershipResponse is not null)
        {
            return ownershipResponse;
        }

        var lessonToUpdate = await _lessonRepository.GetAsync(lesson => lesson.Id == id && lesson.SectionId == sectionId, cancellationToken);

        if (lessonToUpdate is null)
        {
            return new Response(ResponseCode.NotFound, "Lesson not found.");
        }

        _mapper.Map(request, lessonToUpdate);
        await _lessonRepository.UpdateAsync(lessonToUpdate, cancellationToken);
        await InvalidateCourseCachesAsync(courseId, cancellationToken);

        return new Response<LessonDto>(ResponseCode.Success, _mapper.Map<LessonDto>(lessonToUpdate), "Lesson updated.");
    }

    public async Task<IServiceResponse> DeleteAsync(Guid courseId, Guid sectionId, Guid id, CancellationToken cancellationToken = default)
    {
        var ownershipResponse = await EnsureSectionOwnedAsync(courseId, sectionId, cancellationToken);
        if (ownershipResponse is not null)
        {
            return ownershipResponse;
        }

        var lessonToDelete = await _lessonRepository.GetAsync(lesson => lesson.Id == id && lesson.SectionId == sectionId, cancellationToken);

        if (lessonToDelete is null)
        {
            return new Response(ResponseCode.NotFound, "Lesson not found.");
        }

        await _lessonRepository.DeleteAsync(lessonToDelete, cancellationToken);
        await InvalidateCourseCachesAsync(courseId, cancellationToken);

        return new Response(ResponseCode.NoContent, "Lesson deleted.");
    }

    private async Task InvalidateCourseCachesAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CourseTag(courseId), cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CoursesTag, cancellationToken);
    }

    private async Task<IServiceResponse?> EnsureSectionOwnedAsync(Guid courseId, Guid sectionId, CancellationToken cancellationToken)
    {
        var course = await _courseRepository.GetAsync(ownedCourse => ownedCourse.Id == courseId, cancellationToken);
        if (course is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        if (course.InstructorId != _userUtility.GetUserId())
        {
            return new Response(ResponseCode.Forbidden, "Access denied.");
        }

        var sectionExists = await _sectionRepository.CountAsync(section => section.Id == sectionId && section.CourseId == courseId, cancellationToken) > 0;

        if (!sectionExists)
        {
            return new Response(ResponseCode.NotFound, "Section not found.");
        }

        return null;
    }
}
