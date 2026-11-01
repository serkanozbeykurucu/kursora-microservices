using Asp.Versioning;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Ordering.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/orders")]
[ApiVersion("1.0")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(Response<PaginatedResponse<OrderDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetMine([FromQuery] PaginationRequestDto request, CancellationToken cancellationToken)
    {
        return await _orderService.GetMineAsync(request, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Response<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    public async Task<IServiceResponse> GetById(Guid id, CancellationToken cancellationToken)
    {
        return await _orderService.GetByIdAsync(id, cancellationToken);
    }
}
