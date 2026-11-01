using AutoMapper;
using AutoMapper.QueryableExtensions;
using Kursora.Core.Constants;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursora.Ordering.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IOrderRepository orderRepository, IMapper mapper, UserUtility userUtility, ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var ordersQuery = _orderRepository.GetQueryable()
            .AsNoTracking()
            .Where(order => order.UserId == currentUserId)
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id);

        var totalCount = await ordersQuery.CountAsync(cancellationToken);
        var orders = await ordersQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<OrderDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        var page = new PaginatedResponse<OrderDto>
        {
            Items = orders,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return new Response<PaginatedResponse<OrderDto>>(ResponseCode.Success, page, "Orders retrieved.");
    }

    public async Task<IServiceResponse> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetWithItemsAsync(orderId, cancellationToken);
        if (order is null)
        {
            return new Response(ResponseCode.NotFound, "Order not found.");
        }

        var currentUserId = _userUtility.GetUserId();
        var isOwner = order.UserId == currentUserId;
        var isAdmin = _userUtility.IsInRole(RoleConstants.Admin);
        if (!isOwner && !isAdmin)
        {
            return new Response(ResponseCode.Forbidden, "You cannot view this order.");
        }

        _logger.LogInformation("Order retrieved. OrderId: {OrderId} UserId: {UserId}", orderId, currentUserId);

        return new Response<OrderDto>(ResponseCode.Success, _mapper.Map<OrderDto>(order), "Order retrieved.");
    }
}
