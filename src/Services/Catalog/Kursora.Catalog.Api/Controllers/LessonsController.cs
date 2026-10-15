using Asp.Versioning;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Dtos.LessonDtos;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Catalog.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/courses/{courseId:guid}/sections/{sectionId:guid}/lessons")]
[ApiVersion("1.0")]
[Authorize(Roles = RoleConstants.Instructor)]
public class LessonsController : ControllerBase
{
    private readonly ILessonService _lessonService;

    public LessonsController(ILessonService lessonService)
    {
        _lessonService = lessonService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Response<LessonDto>), StatusCodes.Status201Created)]
    public async Task<IServiceResponse> Create(Guid courseId, Guid sectionId, [FromBody] CreateLessonRequest request, CancellationToken cancellationToken)
    {
        return await _lessonService.CreateAsync(courseId, sectionId, request, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Response<LessonDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Update(Guid courseId, Guid sectionId, Guid id, [FromBody] UpdateLessonRequest request, CancellationToken cancellationToken)
    {
        return await _lessonService.UpdateAsync(courseId, sectionId, id, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IServiceResponse> Delete(Guid courseId, Guid sectionId, Guid id, CancellationToken cancellationToken)
    {
        return await _lessonService.DeleteAsync(courseId, sectionId, id, cancellationToken);
    }
}
