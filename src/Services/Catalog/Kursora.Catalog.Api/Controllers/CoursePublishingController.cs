using Asp.Versioning;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Catalog.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/courses")]
[ApiVersion("1.0")]
[Authorize(Roles = RoleConstants.Instructor)]
public class CoursePublishingController : ControllerBase
{
    private readonly ICoursePublishingService _coursePublishingService;

    public CoursePublishingController(ICoursePublishingService coursePublishingService)
    {
        _coursePublishingService = coursePublishingService;
    }

    [HttpPost("{id:guid}/publish")]
    [ProducesResponseType(typeof(Response<CourseDetailDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Publish(Guid id, CancellationToken cancellationToken)
    {
        return await _coursePublishingService.PublishAsync(id, cancellationToken);
    }
}
