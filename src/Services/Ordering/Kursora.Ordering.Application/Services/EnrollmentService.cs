using AutoMapper;
using AutoMapper.QueryableExtensions;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Ordering.Application.Dtos.EnrollmentDtos;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursora.Ordering.Application.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<EnrollmentService> _logger;

    public EnrollmentService(IEnrollmentRepository enrollmentRepository, IMapper mapper, UserUtility userUtility, ILogger<EnrollmentService> logger)
    {
        _enrollmentRepository = enrollmentRepository;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var enrollmentsQuery = _enrollmentRepository.GetQueryable()
            .AsNoTracking()
            .Where(enrollment => enrollment.UserId == currentUserId)
            .OrderByDescending(enrollment => enrollment.CreatedAt)
            .ThenByDescending(enrollment => enrollment.Id);

        var totalCount = await enrollmentsQuery.CountAsync(cancellationToken);
        var enrollments = await enrollmentsQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<EnrollmentDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        var page = new PaginatedResponse<EnrollmentDto>
        {
            Items = enrollments,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return new Response<PaginatedResponse<EnrollmentDto>>(ResponseCode.Success, page, "Enrollments retrieved.");
    }

    public async Task<IServiceResponse> CheckAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var enrolledCourseIds = await _enrollmentRepository.GetEnrolledCourseIdsAsync(currentUserId, new List<Guid> { courseId }, cancellationToken);

        var checkResult = new EnrollmentCheckDto
        {
            CourseId = courseId,
            IsEnrolled = enrolledCourseIds.Contains(courseId)
        };

        _logger.LogInformation(
            "Enrollment checked. UserId: {UserId} CourseId: {CourseId} IsEnrolled: {IsEnrolled}",
            currentUserId,
            courseId,
            checkResult.IsEnrolled);

        return new Response<EnrollmentCheckDto>(ResponseCode.Success, checkResult, "Enrollment status retrieved.");
    }
}
