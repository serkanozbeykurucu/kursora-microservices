using AutoMapper;
using FluentAssertions;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Mappings;
using Kursora.Ordering.Application.Services;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Ordering.Application.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepository = new();
    private readonly Mock<ILogger<OrderService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly OrderService _sut;
    private readonly Guid _userId = Guid.CreateVersion7();

    public OrderServiceTests()
    {
        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<OrderProfile>()).CreateMapper();
        _userUtility.Setup(utility => utility.GetUserId()).Returns(_userId);
        _sut = new OrderService(_orderRepository.Object, mapper, _userUtility.Object, _logger.Object);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNotFound_WhenOrderMissing()
    {
        // Arrange
        var orderId = Guid.CreateVersion7();
        _orderRepository
            .Setup(repository => repository.GetWithItemsAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        // Act
        var serviceResponse = await _sut.GetByIdAsync(orderId, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnForbidden_WhenOrderBelongsToAnotherUserAndCallerIsNotAdmin()
    {
        // Arrange
        var order = CreateOrder(Guid.CreateVersion7());
        SetupOrder(order);
        _userUtility.Setup(utility => utility.IsInRole(RoleConstants.Admin)).Returns(false);

        // Act
        var serviceResponse = await _sut.GetByIdAsync(order.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnSuccess_WhenCallerIsOwner()
    {
        // Arrange
        var order = CreateOrder(_userId);
        SetupOrder(order);
        _userUtility.Setup(utility => utility.IsInRole(RoleConstants.Admin)).Returns(false);

        // Act
        var serviceResponse = await _sut.GetByIdAsync(order.Id, CancellationToken.None);

        // Assert
        var orderResponse = serviceResponse.Should().BeOfType<Response<OrderDto>>().Subject;
        orderResponse.Data!.OrderNumber.Should().Be(order.OrderNumber);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnSuccess_WhenCallerIsAdminAndNotOwner()
    {
        // Arrange
        var order = CreateOrder(Guid.CreateVersion7());
        SetupOrder(order);
        _userUtility.Setup(utility => utility.IsInRole(RoleConstants.Admin)).Returns(true);

        // Act
        var serviceResponse = await _sut.GetByIdAsync(order.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
    }

    private void SetupOrder(Order order)
    {
        _orderRepository
            .Setup(repository => repository.GetWithItemsAsync(order.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
    }

    private static Order CreateOrder(Guid ownerId)
    {
        return new Order
        {
            Id = Guid.CreateVersion7(),
            OrderNumber = "KRS-2026-000001",
            UserId = ownerId,
            Status = OrderStatus.Paid,
            TotalAmount = 49m,
            Items = new List<OrderItem>
            {
                new() { CourseId = Guid.CreateVersion7(), Title = "Docker Basics", Price = 49m, InstructorId = Guid.CreateVersion7() }
            }
        };
    }
}
