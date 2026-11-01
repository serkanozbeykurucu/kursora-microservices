using Asp.Versioning;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.CartDtos;
using Kursora.Ordering.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Ordering.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/cart")]
[ApiVersion("1.0")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(Response<CartDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Get(CancellationToken cancellationToken)
    {
        return await _cartService.GetAsync(cancellationToken);
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(Response<CartDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IServiceResponse> AddItem([FromBody] AddCartItemRequest request, CancellationToken cancellationToken)
    {
        return await _cartService.AddItemAsync(request, cancellationToken);
    }

    [HttpDelete("items/{courseId:guid}")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    public async Task<IServiceResponse> RemoveItem(Guid courseId, CancellationToken cancellationToken)
    {
        return await _cartService.RemoveItemAsync(courseId, cancellationToken);
    }

    [HttpDelete]
    [ProducesResponseType(typeof(Response), StatusCodes.Status204NoContent)]
    public async Task<IServiceResponse> Clear(CancellationToken cancellationToken)
    {
        return await _cartService.ClearAsync(cancellationToken);
    }
}
