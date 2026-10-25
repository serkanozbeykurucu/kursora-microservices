using AutoMapper;
using FluentValidation;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Dtos.SectionDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Application.Validators;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;

namespace Kursora.Catalog.Application.Services;

public class SectionService : ISectionService
{
    private readonly IGenericRepository<Section> _sectionRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly ICacheService _cacheService;
    private readonly IValidator<CreateSectionRequest> _createValidator;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;

    public SectionService(
        IGenericRepository<Section> sectionRepository,
        ICourseRepository courseRepository,
        ICacheService cacheService,
        IValidator<CreateSectionRequest> createValidator,
        IMapper mapper,
        UserUtility userUtility)
    {
        _sectionRepository = sectionRepository;
        _courseRepository = courseRepository;
        _cacheService = cacheService;
        _createValidator = createValidator;
        _mapper = mapper;
        _userUtility = userUtility;
    }

    public async Task<IServiceResponse> CreateAsync(Guid courseId, CreateSectionRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var ownershipResponse = await EnsureCourseOwnedAsync(courseId, cancellationToken);
        if (ownershipResponse is not null)
        {
            return ownershipResponse;
        }

        var section = _mapper.Map<Section>(request);
        section.CourseId = courseId;

        await _sectionRepository.AddAsync(section, cancellationToken);
        await InvalidateCourseCachesAsync(courseId, cancellationToken);

        return new Response<SectionDto>(ResponseCode.Created, _mapper.Map<SectionDto>(section), "Section created.");
    }

    public async Task<IServiceResponse> UpdateAsync(Guid courseId, Guid id, UpdateSectionRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new UpdateSectionRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var ownershipResponse = await EnsureCourseOwnedAsync(courseId, cancellationToken);
        if (ownershipResponse is not null)
        {
            return ownershipResponse;
        }

        var sectionToUpdate = await _sectionRepository.GetAsync(section => section.Id == id && section.CourseId == courseId, cancellationToken);

        if (sectionToUpdate is null)
        {
            return new Response(ResponseCode.NotFound, "Section not found.");
        }

        _mapper.Map(request, sectionToUpdate);
        await _sectionRepository.UpdateAsync(sectionToUpdate, cancellationToken);
        await InvalidateCourseCachesAsync(courseId, cancellationToken);

        return new Response<SectionDto>(ResponseCode.Success, _mapper.Map<SectionDto>(sectionToUpdate), "Section updated.");
    }

    public async Task<IServiceResponse> DeleteAsync(Guid courseId, Guid id, CancellationToken cancellationToken = default)
    {
        var ownershipResponse = await EnsureCourseOwnedAsync(courseId, cancellationToken);
        if (ownershipResponse is not null)
        {
            return ownershipResponse;
        }

        var sectionToDelete = await _sectionRepository.GetAsync(section => section.Id == id && section.CourseId == courseId, cancellationToken);

        if (sectionToDelete is null)
        {
            return new Response(ResponseCode.NotFound, "Section not found.");
        }

        await _sectionRepository.DeleteAsync(sectionToDelete, cancellationToken);
        await InvalidateCourseCachesAsync(courseId, cancellationToken);

        return new Response(ResponseCode.NoContent, "Section deleted.");
    }

    private async Task InvalidateCourseCachesAsync(Guid courseId, CancellationToken cancellationToken)
    {
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CourseTag(courseId), cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CoursesTag, cancellationToken);
    }

    private async Task<IServiceResponse?> EnsureCourseOwnedAsync(Guid courseId, CancellationToken cancellationToken)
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

        return null;
    }
}
