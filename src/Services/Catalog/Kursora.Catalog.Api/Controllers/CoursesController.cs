using Asp.Versioning;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Constants;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Catalog.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Response<PaginatedResponse<CourseSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Search([FromQuery] CourseSearchRequest request, CancellationToken cancellationToken)
    {
        return await _courseService.SearchAsync(request, cancellationToken);
    }

    [HttpGet("mine")]
    [Authorize(Roles = RoleConstants.Instructor)]
    [ProducesResponseType(typeof(Response<PaginatedResponse<CourseSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetMine([FromQuery] PaginationRequestDto request, CancellationToken cancellationToken)
    {
        return await _courseService.GetMineAsync(request, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Response<CourseDetailDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetById(Guid id, CancellationToken cancellationToken)
    {
        return await _courseService.GetByIdAsync(id, cancellationToken);
    }

    [HttpPost]
    [Authorize(Roles = RoleConstants.Instructor)]
    [ProducesResponseType(typeof(Response<CourseDetailDto>), StatusCodes.Status201Created)]
    public async Task<IServiceResponse> Create([FromBody] CreateCourseRequest request, CancellationToken cancellationToken)
    {
        return await _courseService.CreateAsync(request, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleConstants.Instructor)]
    [ProducesResponseType(typeof(Response<CourseDetailDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Update(Guid id, [FromBody] UpdateCourseRequest request, CancellationToken cancellationToken)
    {
        return await _courseService.UpdateAsync(id, request, cancellationToken);
    }

    [HttpPost("{id:guid}/archive")]
    [Authorize(Roles = $"{RoleConstants.Instructor},{RoleConstants.Admin}")]
    [ProducesResponseType(typeof(Response<CourseDetailDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Archive(Guid id, CancellationToken cancellationToken)
    {
        return await _courseService.ArchiveAsync(id, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{RoleConstants.Instructor},{RoleConstants.Admin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IServiceResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _courseService.DeleteAsync(id, cancellationToken);
    }
}
