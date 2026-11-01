using Asp.Versioning;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.EnrollmentDtos;
using Kursora.Ordering.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Ordering.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/enrollments")]
[ApiVersion("1.0")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly IEnrollmentService _enrollmentService;

    public EnrollmentsController(IEnrollmentService enrollmentService)
    {
        _enrollmentService = enrollmentService;
    }

    [HttpGet("mine")]
    [ProducesResponseType(typeof(Response<PaginatedResponse<EnrollmentDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetMine([FromQuery] PaginationRequestDto request, CancellationToken cancellationToken)
    {
        return await _enrollmentService.GetMineAsync(request, cancellationToken);
    }

    [HttpGet("check")]
    [ProducesResponseType(typeof(Response<EnrollmentCheckDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Check([FromQuery] Guid courseId, CancellationToken cancellationToken)
    {
        return await _enrollmentService.CheckAsync(courseId, cancellationToken);
    }
}
