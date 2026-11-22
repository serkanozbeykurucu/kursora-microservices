using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Kursora.Ordering.Application.Dtos.CatalogDtos;
using Kursora.Ordering.Application.Dtos.CheckoutDtos;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Application.Dtos.PaymentDtos;
using Kursora.Ordering.Application.Interfaces.Infrastructure;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Mappings;
using Kursora.Ordering.Application.Services;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Ordering.Application.Tests.Services;

public class CheckoutServiceTests
{
    private readonly Mock<ICartRepository> _cartRepository = new();
    private readonly Mock<IOrderRepository> _orderRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<IIdempotencyRecordRepository> _idempotencyRecordRepository = new();
    private readonly Mock<ICatalogClient> _catalogClient = new();
    private readonly Mock<IPaymentGateway> _paymentGateway = new();
    private readonly Mock<IEventPublisher> _eventPublisher = new();
    private readonly Mock<IOrderingMetrics> _orderingMetrics = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<CheckoutRequest>> _checkoutValidator = new();
    private readonly Mock<ILogger<CheckoutService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly IMapper _mapper;
    private readonly CheckoutService _sut;
    private readonly Guid _userId = Guid.CreateVersion7();
    private readonly Guid _courseId = Guid.CreateVersion7();
    private readonly Guid _instructorId = Guid.CreateVersion7();

    public CheckoutServiceTests()
    {
        _mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<CartProfile>();
            configuration.AddProfile<OrderProfile>();
        }).CreateMapper();

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_userId);
        _userUtility.Setup(utility => utility.GetUserEmail()).Returns("student@kursora.dev");
        _userUtility.Setup(utility => utility.GetFullName()).Returns("Test Student");

        _checkoutValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<CheckoutRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _unitOfWork
            .Setup(unitOfWork => unitOfWork.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<IServiceResponse>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<IServiceResponse>> operation, CancellationToken cancellationToken) => operation(cancellationToken));

        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _orderRepository
            .Setup(repository => repository.CountForYearAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        _orderRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order order, CancellationToken _) => order);

        _enrollmentRepository
            .Setup(repository => repository.AddRangeAsync(It.IsAny<List<Enrollment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<Enrollment> enrollments, CancellationToken _) => enrollments);

        _idempotencyRecordRepository
            .Setup(repository => repository.AddAsync(It.IsAny<IdempotencyRecord>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyRecord record, CancellationToken _) => record);

        _cartRepository
            .Setup(repository => repository.ClearItemsAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _eventPublisher
            .Setup(publisher => publisher.PublishAsync(It.IsAny<IntegrationBaseEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new CheckoutService(
            _cartRepository.Object,
            _orderRepository.Object,
            _enrollmentRepository.Object,
            _idempotencyRecordRepository.Object,
            _catalogClient.Object,
            _paymentGateway.Object,
            _eventPublisher.Object,
            _orderingMetrics.Object,
            _unitOfWork.Object,
            _checkoutValidator.Object,
            _mapper,
            _userUtility.Object,
            _logger.Object);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnBadRequest_WhenIdempotencyKeyMissing()
    {
        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), null, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        _checkoutValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<CheckoutRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new List<ValidationFailure>
            {
                new("CardNumber", "Card number is required.")
            }));

        // Act
        var serviceResponse = await _sut.CheckoutAsync(new CheckoutRequest(), "key-1", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReplayStoredResponse_WhenIdempotencyKeyExists()
    {
        // Arrange
        var storedOrder = new OrderDto
        {
            Id = Guid.CreateVersion7(),
            OrderNumber = "KRS-2026-000001",
            Status = nameof(OrderStatus.Paid)
        };
        _idempotencyRecordRepository
            .Setup(repository => repository.GetByKeyAsync(_userId, "key-replay", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IdempotencyRecord
            {
                Key = "key-replay",
                UserId = _userId,
                ResponseCode = (int)ResponseCode.Created,
                ResponseBody = System.Text.Json.JsonSerializer.Serialize(storedOrder, new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                })
            });

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-replay", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        _paymentGateway.Verify(
            gateway => gateway.ChargeAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _orderRepository.Verify(repository => repository.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnBadRequest_WhenCartIsEmpty()
    {
        // Arrange
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-empty", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnServiceUnavailable_WhenCatalogIsDown()
    {
        // Arrange
        SetupCartWithItem();
        _catalogClient
            .Setup(client => client.LookupCoursesAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response(ResponseCode.ServiceUnavailable, "Course catalog is temporarily unavailable."));

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-503", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.ServiceUnavailable);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnUnprocessableEntity_WhenCourseIsNotPurchasable()
    {
        // Arrange
        SetupCartWithItem();
        SetupLookup(new List<CourseLookupDto>
        {
            new()
            {
                Id = _courseId,
                Title = "Draft Course",
                Price = 49m,
                Status = "Draft",
                InstructorId = _instructorId
            }
        });
        SetupNoEnrollment();

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-draft", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnUnprocessableEntity_WhenBuyerOwnsCourse()
    {
        // Arrange
        SetupCartWithItem();
        SetupLookup(new List<CourseLookupDto>
        {
            CreatePublishedCourse(instructorId: _userId)
        });
        SetupNoEnrollment();

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-own", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldReturnUnprocessableEntity_WhenAlreadyEnrolled()
    {
        // Arrange
        SetupCartWithItem();
        SetupLookup(new List<CourseLookupDto> { CreatePublishedCourse() });
        _enrollmentRepository
            .Setup(repository => repository.GetEnrolledCourseIdsAsync(_userId, It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { _courseId });

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-enrolled", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldRecordPaymentFailed_WhenCardEndsWith0000()
    {
        // Arrange
        SetupHappyPathPrerequisites();
        _paymentGateway
            .Setup(gateway => gateway.ChargeAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentChargeResult { IsSuccessful = false, FailureReason = "Card was declined." });

        // Act
        var serviceResponse = await _sut.CheckoutAsync(
            new CheckoutRequest { CardNumber = "4111111111110000" },
            "key-declined",
            CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<OrderPaymentFailed>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _orderingMetrics.Verify(metrics => metrics.RecordPaymentFailed(), Times.Once);
        _orderingMetrics.Verify(metrics => metrics.RecordOrderCompleted(), Times.Never);
        _cartRepository.Verify(repository => repository.ClearItemsAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<IServiceResponse>>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldRecordPaymentFailed_WhenGatewayFailsRandomly()
    {
        // Arrange
        SetupHappyPathPrerequisites();
        _paymentGateway
            .Setup(gateway => gateway.ChargeAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentChargeResult { IsSuccessful = false, FailureReason = "Payment provider declined the charge." });

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-random-fail", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<OrderPaymentFailed>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _orderingMetrics.Verify(metrics => metrics.RecordPaymentFailed(), Times.Once);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldCompleteOrder_WhenTotalIsZero()
    {
        // Arrange
        SetupCartWithItem(price: 0m);
        SetupLookup(new List<CourseLookupDto> { CreatePublishedCourse(price: 0m) });
        SetupNoEnrollment();
        _paymentGateway
            .Setup(gateway => gateway.ChargeAsync(It.IsAny<string>(), 0m, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentChargeResult { IsSuccessful = true });

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-free", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<OrderCompleted>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _orderingMetrics.Verify(metrics => metrics.RecordOrderCompleted(), Times.Once);
        _cartRepository.Verify(repository => repository.ClearItemsAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldCompletePaidOrder_WhenPaymentSucceeds()
    {
        // Arrange
        SetupHappyPathPrerequisites();
        _paymentGateway
            .Setup(gateway => gateway.ChargeAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentChargeResult { IsSuccessful = true });

        // Act
        var serviceResponse = await _sut.CheckoutAsync(ValidRequest(), "key-success", CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        var typedResponse = serviceResponse.Should().BeOfType<Response<OrderDto>>().Subject;
        typedResponse.Data.Should().NotBeNull();
        typedResponse.Data!.Status.Should().Be(nameof(OrderStatus.Paid));

        _enrollmentRepository.Verify(
            repository => repository.AddRangeAsync(It.Is<List<Enrollment>>(enrollments => enrollments.Count == 1), It.IsAny<CancellationToken>()),
            Times.Once);
        _cartRepository.Verify(repository => repository.ClearItemsAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Once);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<OrderCompleted>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _orderingMetrics.Verify(metrics => metrics.RecordOrderCompleted(), Times.Once);
        _orderingMetrics.Verify(metrics => metrics.RecordPaymentFailed(), Times.Never);
        _unitOfWork.Verify(unitOfWork => unitOfWork.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _idempotencyRecordRepository.Verify(
            repository => repository.AddAsync(It.IsAny<IdempotencyRecord>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static CheckoutRequest ValidRequest()
    {
        return new CheckoutRequest { CardNumber = "4111111111111111" };
    }

    private void SetupHappyPathPrerequisites()
    {
        SetupCartWithItem();
        SetupLookup(new List<CourseLookupDto> { CreatePublishedCourse() });
        SetupNoEnrollment();
    }

    private void SetupCartWithItem(decimal price = 99m)
    {
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cart
            {
                Id = Guid.CreateVersion7(),
                UserId = _userId,
                Items = new List<CartItem>
                {
                    new()
                    {
                        CourseId = _courseId,
                        Title = "Test Course",
                        Price = price,
                        InstructorId = _instructorId
                    }
                }
            });
    }

    private void SetupLookup(List<CourseLookupDto> courses)
    {
        _catalogClient
            .Setup(client => client.LookupCoursesAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response<List<CourseLookupDto>>(ResponseCode.Success, courses));
    }

    private void SetupNoEnrollment()
    {
        _enrollmentRepository
            .Setup(repository => repository.GetEnrolledCourseIdsAsync(_userId, It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());
    }

    private CourseLookupDto CreatePublishedCourse(Guid? instructorId = null, decimal price = 99m)
    {
        return new CourseLookupDto
        {
            Id = _courseId,
            Title = "Test Course",
            Price = price,
            Status = "Published",
            InstructorId = instructorId ?? _instructorId
        };
    }
}
