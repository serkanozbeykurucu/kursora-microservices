using Asp.Versioning;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.CheckoutDtos;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Ordering.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/checkout")]
[ApiVersion("1.0")]
[Authorize]
public class CheckoutController : ControllerBase
{
    private const string _idempotencyKeyHeader = "Idempotency-Key";

    private readonly ICheckoutService _checkoutService;

    public CheckoutController(ICheckoutService checkoutService)
    {
        _checkoutService = checkoutService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Response<OrderDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Response<OrderDto>), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IServiceResponse> Checkout([FromBody] CheckoutRequest request, CancellationToken cancellationToken)
    {
        var idempotencyKey = Request.Headers[_idempotencyKeyHeader].FirstOrDefault();
        return await _checkoutService.CheckoutAsync(request, idempotencyKey, cancellationToken);
    }
}
