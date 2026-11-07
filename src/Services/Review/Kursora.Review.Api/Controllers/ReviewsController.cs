using Asp.Versioning;
using Kursora.Core.Responses;
using Kursora.Review.Application.Dtos.ReviewDtos;
using Kursora.Review.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Review.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/reviews")]
[ApiVersion("1.0")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Response<PaginatedResponse<ReviewDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    public async Task<IServiceResponse> GetByCourse([FromQuery] ReviewSearchRequest request, CancellationToken cancellationToken)
    {
        return await _reviewService.GetByCourseAsync(request, cancellationToken);
    }

    [HttpGet("summary")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Response<RatingSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    public async Task<IServiceResponse> GetSummary([FromQuery] Guid courseId, CancellationToken cancellationToken)
    {
        return await _reviewService.GetSummaryAsync(courseId, cancellationToken);
    }

    [HttpGet("mine")]
    [Authorize]
    [ProducesResponseType(typeof(Response<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    public async Task<IServiceResponse> GetMine([FromQuery] Guid courseId, CancellationToken cancellationToken)
    {
        return await _reviewService.GetMineAsync(courseId, cancellationToken);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(Response<ReviewDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
    public async Task<IServiceResponse> Create([FromBody] CreateReviewRequest request, CancellationToken cancellationToken)
    {
        return await _reviewService.CreateAsync(request, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(Response<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    public async Task<IServiceResponse> Update(Guid id, [FromBody] UpdateReviewRequest request, CancellationToken cancellationToken)
    {
        return await _reviewService.UpdateAsync(id, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(Response), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    public async Task<IServiceResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _reviewService.DeleteAsync(id, cancellationToken);
    }
}
