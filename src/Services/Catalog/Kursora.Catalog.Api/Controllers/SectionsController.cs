using Asp.Versioning;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Dtos.SectionDtos;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Catalog.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/courses/{courseId:guid}/sections")]
[ApiVersion("1.0")]
[Authorize(Roles = RoleConstants.Instructor)]
public class SectionsController : ControllerBase
{
    private readonly ISectionService _sectionService;

    public SectionsController(ISectionService sectionService)
    {
        _sectionService = sectionService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Response<SectionDto>), StatusCodes.Status201Created)]
    public async Task<IServiceResponse> Create(Guid courseId, [FromBody] CreateSectionRequest request, CancellationToken cancellationToken)
    {
        return await _sectionService.CreateAsync(courseId, request, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Response<SectionDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Update(Guid courseId, Guid id, [FromBody] UpdateSectionRequest request, CancellationToken cancellationToken)
    {
        return await _sectionService.UpdateAsync(courseId, id, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IServiceResponse> Delete(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        return await _sectionService.DeleteAsync(courseId, id, cancellationToken);
    }
}
