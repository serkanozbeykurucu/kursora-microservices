using Asp.Versioning;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Catalog.Api.Controllers;

[ApiController]
[Route("internal/v{version:apiVersion}/courses")]
[ApiVersion("1.0")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalCoursesController : ControllerBase
{
    private readonly ICourseLookupService _courseLookupService;

    public InternalCoursesController(ICourseLookupService courseLookupService)
    {
        _courseLookupService = courseLookupService;
    }

    [HttpPost("lookup")]
    public async Task<IServiceResponse> Lookup([FromBody] CourseLookupRequest request, CancellationToken cancellationToken)
    {
        return await _courseLookupService.LookupAsync(request, cancellationToken);
    }
}
