using AutoMapper;
using AutoMapper.QueryableExtensions;
using FluentValidation;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Application.Slugs;
using Kursora.Catalog.Application.Validators;
using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Constants;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursora.Catalog.Application.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IValidator<CreateCourseRequest> _createValidator;
    private readonly IMapper _mapper;
    private readonly ILogger<CourseService> _logger;
    private readonly UserUtility _userUtility;

    public CourseService(ICourseRepository courseRepository, IValidator<CreateCourseRequest> createValidator, IMapper mapper, ILogger<CourseService> logger, UserUtility userUtility)
    {
        _courseRepository = courseRepository;
        _createValidator = createValidator;
        _mapper = mapper;
        _logger = logger;
        _userUtility = userUtility;
    }

    public async Task<IServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var courseDetail = await _courseRepository.GetQueryable()
            .AsNoTracking()
            .Where(course => course.Id == id)
            .ProjectTo<CourseDetailDto>(_mapper.ConfigurationProvider)
            .FirstOrDefaultAsync(cancellationToken);

        if (courseDetail is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        var isDraftHiddenFromCaller = courseDetail.Status == CourseStatus.Draft.ToString() && !IsCourseOwnerOrAdmin(courseDetail.InstructorId);

        if (isDraftHiddenFromCaller)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        return new Response<CourseDetailDto>(ResponseCode.Success, courseDetail);
    }

    public async Task<IServiceResponse> SearchAsync(CourseSearchRequest request, CancellationToken cancellationToken = default)
    {
        var hasInvalidPriceRange = request.MinPrice is not null && request.MaxPrice is not null && request.MinPrice > request.MaxPrice;

        if (hasInvalidPriceRange)
        {
            return new Response(ResponseCode.BadRequest, "Min price cannot be greater than max price.");
        }

        var publishedCoursesQuery = _courseRepository.GetQueryable().AsNoTracking().Where(course => course.Status == CourseStatus.Published);

        publishedCoursesQuery = ApplySearchFilters(publishedCoursesQuery, request);
        publishedCoursesQuery = ApplySearchSort(publishedCoursesQuery, request.Sort);

        var totalCount = await publishedCoursesQuery.CountAsync(cancellationToken);
        var courses = await publishedCoursesQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<CourseSummaryDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        var page = new PaginatedResponse<CourseSummaryDto>
        {
            Items = courses,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return new Response<PaginatedResponse<CourseSummaryDto>>(ResponseCode.Success, page);
    }

    public async Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default)
    {
        var instructorId = _userUtility.GetUserId();
        var myCoursesQuery = _courseRepository.GetQueryable().AsNoTracking().Where(course => course.InstructorId == instructorId).OrderByDescending(course => course.CreatedAt);

        var totalCount = await myCoursesQuery.CountAsync(cancellationToken);
        var myCourses = await myCoursesQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<CourseSummaryDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        var page = new PaginatedResponse<CourseSummaryDto>
        {
            Items = myCourses,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return new Response<PaginatedResponse<CourseSummaryDto>>(ResponseCode.Success, page);
    }

    public async Task<IServiceResponse> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var categoryExists = await _courseRepository.CategoryExistsAsync(request.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            return new Response(ResponseCode.NotFound, "Category not found.");
        }

        var slugCandidate = SlugGenerator.Generate(request.Title);
        if (string.IsNullOrWhiteSpace(slugCandidate))
        {
            return new Response(ResponseCode.BadRequest, "Title must produce a valid slug.");
        }

        var matchingSlugCount = await _courseRepository.CountAsync(course => course.Slug == slugCandidate, cancellationToken);

        if (matchingSlugCount > 0)
        {
            return new Response(ResponseCode.Conflict, "A course with this title already exists.");
        }

        var course = _mapper.Map<Course>(request);
        course.Slug = slugCandidate;
        course.InstructorId = _userUtility.GetUserId();
        course.InstructorName = _userUtility.GetFullName() ?? _userUtility.GetUserName() ?? string.Empty;
        course.Status = CourseStatus.Draft;

        await _courseRepository.AddAsync(course, cancellationToken);

        _logger.LogInformation("Course created. CourseId: {CourseId}", course.Id);

        return new Response<CourseDetailDto>(ResponseCode.Created, _mapper.Map<CourseDetailDto>(course), "Course created.");
    }

    public async Task<IServiceResponse> UpdateAsync(Guid id, UpdateCourseRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new UpdateCourseRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var courseToUpdate = await _courseRepository.GetAsync(course => course.Id == id, cancellationToken);
        if (courseToUpdate is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        if (courseToUpdate.InstructorId != _userUtility.GetUserId())
        {
            return new Response(ResponseCode.Forbidden, "Access denied.");
        }

        var categoryExists = await _courseRepository.CategoryExistsAsync(request.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            return new Response(ResponseCode.NotFound, "Category not found.");
        }

        if (courseToUpdate.Status == CourseStatus.Draft)
        {
            var slugCandidate = SlugGenerator.Generate(request.Title);
            if (string.IsNullOrWhiteSpace(slugCandidate))
            {
                return new Response(ResponseCode.BadRequest, "Title must produce a valid slug.");
            }

            var matchingSlugCount = await _courseRepository.CountAsync(
                course => course.Slug == slugCandidate && course.Id != id,
                cancellationToken);

            if (matchingSlugCount > 0)
            {
                return new Response(ResponseCode.Conflict, "A course with this title already exists.");
            }

            courseToUpdate.Slug = slugCandidate;
        }

        _mapper.Map(request, courseToUpdate);
        await _courseRepository.UpdateAsync(courseToUpdate, cancellationToken);

        _logger.LogInformation("Course updated. CourseId: {CourseId}", courseToUpdate.Id);

        return new Response<CourseDetailDto>(ResponseCode.Success, _mapper.Map<CourseDetailDto>(courseToUpdate), "Course updated.");
    }

    public async Task<IServiceResponse> ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var courseToArchive = await _courseRepository.GetAsync(course => course.Id == id, cancellationToken);
        if (courseToArchive is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        if (!IsCourseOwnerOrAdmin(courseToArchive.InstructorId))
        {
            return new Response(ResponseCode.Forbidden, "Access denied.");
        }

        if (courseToArchive.Status != CourseStatus.Published)
        {
            return new Response(ResponseCode.UnprocessableEntity, "Only published courses can be archived.");
        }

        courseToArchive.Status = CourseStatus.Archived;
        await _courseRepository.UpdateAsync(courseToArchive, cancellationToken);

        _logger.LogInformation("Course archived. CourseId: {CourseId}", courseToArchive.Id);

        return new Response<CourseDetailDto>(ResponseCode.Success, _mapper.Map<CourseDetailDto>(courseToArchive), "Course archived.");
    }

    public async Task<IServiceResponse> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var courseToDelete = await _courseRepository.GetAsync(course => course.Id == id, cancellationToken);
        if (courseToDelete is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        if (!IsCourseOwnerOrAdmin(courseToDelete.InstructorId))
        {
            return new Response(ResponseCode.Forbidden, "Access denied.");
        }

        if (courseToDelete.Status != CourseStatus.Draft)
        {
            return new Response(ResponseCode.UnprocessableEntity, "Only draft courses can be deleted.");
        }

        await _courseRepository.HardDeleteAsync(courseToDelete, cancellationToken);

        _logger.LogInformation("Draft course deleted. CourseId: {CourseId}", courseToDelete.Id);

        return new Response(ResponseCode.NoContent, "Course deleted.");
    }

    private bool IsCourseOwnerOrAdmin(Guid instructorId)
    {
        if (!_userUtility.IsAuthenticated)
        {
            return false;
        }

        return instructorId == _userUtility.GetUserId() || _userUtility.IsInRole(RoleConstants.Admin);
    }

    private IQueryable<Course> ApplySearchFilters(IQueryable<Course> coursesQuery, CourseSearchRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            coursesQuery = _courseRepository.ApplyTextSearch(coursesQuery, request.Search.Trim());
        }

        if (request.CategoryId is not null)
        {
            coursesQuery = coursesQuery.Where(course => course.CategoryId == request.CategoryId.Value);
        }

        if (request.Level is not null)
        {
            coursesQuery = coursesQuery.Where(course => course.Level == request.Level.Value);
        }

        if (request.MinPrice is not null)
        {
            coursesQuery = coursesQuery.Where(course => course.Price >= request.MinPrice.Value);
        }

        if (request.MaxPrice is not null)
        {
            coursesQuery = coursesQuery.Where(course => course.Price <= request.MaxPrice.Value);
        }

        if (request.MinRating is not null)
        {
            coursesQuery = coursesQuery.Where(course => course.AverageRating >= request.MinRating.Value);
        }

        return coursesQuery;
    }

    private static IQueryable<Course> ApplySearchSort(IQueryable<Course> coursesQuery, CourseSort sort)
    {
        return sort switch
        {
            CourseSort.Popular => coursesQuery.OrderByDescending(course => course.EnrollmentCount)
                .ThenByDescending(course => course.PublishedAt),
            CourseSort.Rating => coursesQuery.OrderByDescending(course => course.AverageRating)
                .ThenByDescending(course => course.RatingCount),
            CourseSort.PriceAsc => coursesQuery.OrderBy(course => course.Price)
                .ThenByDescending(course => course.PublishedAt),
            CourseSort.PriceDesc => coursesQuery.OrderByDescending(course => course.Price)
                .ThenByDescending(course => course.PublishedAt),
            _ => coursesQuery.OrderByDescending(course => course.PublishedAt)
                .ThenByDescending(course => course.CreatedAt)
        };
    }
}

