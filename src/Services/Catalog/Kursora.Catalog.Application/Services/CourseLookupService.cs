using AutoMapper;
using AutoMapper.QueryableExtensions;
using FluentValidation;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Responses;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Catalog.Application.Services;

public class CourseLookupService : ICourseLookupService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IValidator<CourseLookupRequest> _lookupValidator;
    private readonly IMapper _mapper;

    public CourseLookupService(ICourseRepository courseRepository, IValidator<CourseLookupRequest> lookupValidator, IMapper mapper)
    {
        _courseRepository = courseRepository;
        _lookupValidator = lookupValidator;
        _mapper = mapper;
    }

    public async Task<IServiceResponse> LookupAsync(CourseLookupRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _lookupValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var distinctCourseIds = request.CourseIds.Distinct().ToList();

        var foundCourses = await _courseRepository.GetQueryable()
            .AsNoTracking()
            .Where(course => distinctCourseIds.Contains(course.Id))
            .ProjectTo<CourseLookupDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return new Response<List<CourseLookupDto>>(ResponseCode.Success, foundCourses);
    }
}
