using System.Text.Json;
using AutoMapper;
using FluentValidation;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Kursora.Ordering.Application.Checkout;
using Kursora.Ordering.Application.Dtos.CatalogDtos;
using Kursora.Ordering.Application.Dtos.CheckoutDtos;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Application.Interfaces.Infrastructure;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Interfaces.Services;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Kursora.Ordering.Application.Services;

public class CheckoutService : ICheckoutService
{
    private const string _publishedStatus = "Published";

    private static readonly JsonSerializerOptions _idempotencyJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ICartRepository _cartRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IIdempotencyRecordRepository _idempotencyRecordRepository;
    private readonly ICatalogClient _catalogClient;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IEventPublisher _eventPublisher;
    private readonly IOrderingMetrics _orderingMetrics;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CheckoutRequest> _checkoutValidator;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<CheckoutService> _logger;
    private readonly OrderNumberFormatter _orderNumberFormatter;

    public CheckoutService(
        ICartRepository cartRepository,
        IOrderRepository orderRepository,
        IEnrollmentRepository enrollmentRepository,
        IIdempotencyRecordRepository idempotencyRecordRepository,
        ICatalogClient catalogClient,
        IPaymentGateway paymentGateway,
        IEventPublisher eventPublisher,
        IOrderingMetrics orderingMetrics,
        IUnitOfWork unitOfWork,
        IValidator<CheckoutRequest> checkoutValidator,
        IMapper mapper,
        UserUtility userUtility,
        ILogger<CheckoutService> logger)
    {
        _cartRepository = cartRepository;
        _orderRepository = orderRepository;
        _enrollmentRepository = enrollmentRepository;
        _idempotencyRecordRepository = idempotencyRecordRepository;
        _catalogClient = catalogClient;
        _paymentGateway = paymentGateway;
        _eventPublisher = eventPublisher;
        _orderingMetrics = orderingMetrics;
        _unitOfWork = unitOfWork;
        _checkoutValidator = checkoutValidator;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
        _orderNumberFormatter = new OrderNumberFormatter();
    }

    public async Task<IServiceResponse> CheckoutAsync(CheckoutRequest request, string? idempotencyKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return new Response(ResponseCode.BadRequest, "Idempotency-Key header is required.");
        }

        var validation = await _checkoutValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var currentUserId = _userUtility.GetUserId();
        var existingIdempotencyResponse = await TryGetStoredResponseAsync(currentUserId, idempotencyKey, cancellationToken);
        if (existingIdempotencyResponse is not null)
        {
            return existingIdempotencyResponse;
        }

        var cartToCheckout = await _cartRepository.GetWithItemsAsync(currentUserId, cancellationToken);
        if (cartToCheckout is null || cartToCheckout.Items.Count == 0)
        {
            return new Response(ResponseCode.BadRequest, "Your cart is empty.");
        }

        var purchasableCoursesResponse = await GetPurchasableCoursesAsync(cartToCheckout, currentUserId, cancellationToken);
        if (purchasableCoursesResponse is not Response<List<CourseLookupDto>> { Data: { } purchasableCourses })
        {
            return purchasableCoursesResponse;
        }

        var totalAmount = purchasableCourses.Sum(course => course.Price);
        var paymentResult = await _paymentGateway.ChargeAsync(request.CardNumber, totalAmount, cancellationToken);
        if (!paymentResult.IsSuccessful)
        {
            return await RecordFailedPaymentAsync(
                cartToCheckout,
                purchasableCourses,
                paymentResult.FailureReason ?? "Payment failed.",
                idempotencyKey,
                cancellationToken);
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var paidOrder = await BuildPaidOrderAsync(cartToCheckout, purchasableCourses, transactionToken);
            await _orderRepository.AddAsync(paidOrder, transactionToken);

            var enrollmentsToCreate = BuildEnrollments(paidOrder);
            await _enrollmentRepository.AddRangeAsync(enrollmentsToCreate, transactionToken);

            await _cartRepository.ClearItemsAsync(cartToCheckout, transactionToken);

            await _eventPublisher.PublishAsync(BuildOrderCompletedEvent(paidOrder), transactionToken);
            await _unitOfWork.SaveChangesAsync(transactionToken);

            var orderResponse = new Response<OrderDto>(ResponseCode.Created, _mapper.Map<OrderDto>(paidOrder), "Order completed.");
            await StoreIdempotencyResponseAsync(currentUserId, idempotencyKey, orderResponse, transactionToken);

            _orderingMetrics.RecordOrderCompleted();
            _logger.LogInformation(
                "Checkout completed. OrderId: {OrderId} OrderNumber: {OrderNumber} UserId: {UserId}",
                paidOrder.Id,
                paidOrder.OrderNumber,
                currentUserId);

            return orderResponse;
        }, cancellationToken);
    }

    private async Task<IServiceResponse> GetPurchasableCoursesAsync(Cart cartToCheckout, Guid currentUserId, CancellationToken cancellationToken)
    {
        var courseIds = cartToCheckout.Items.Select(item => item.CourseId).ToList();
        var lookupResponse = await _catalogClient.LookupCoursesAsync(courseIds, cancellationToken);
        if (lookupResponse is not Response<List<CourseLookupDto>> { Data: { } lookedUpCourses })
        {
            return lookupResponse;
        }

        var coursesById = lookedUpCourses.ToDictionary(course => course.Id);
        var invalidTitles = new List<string>();

        foreach (var cartItem in cartToCheckout.Items)
        {
            if (!coursesById.TryGetValue(cartItem.CourseId, out var lookedUpCourse))
            {
                invalidTitles.Add(cartItem.Title);
                continue;
            }

            var isPublished = string.Equals(lookedUpCourse.Status, _publishedStatus, StringComparison.Ordinal);
            var isOwnCourse = lookedUpCourse.InstructorId == currentUserId;
            if (!isPublished || isOwnCourse)
            {
                invalidTitles.Add(lookedUpCourse.Title);
            }
        }

        var enrolledCourseIds = await _enrollmentRepository.GetEnrolledCourseIdsAsync(currentUserId, courseIds, cancellationToken);
        foreach (var enrolledCourseId in enrolledCourseIds)
        {
            if (coursesById.TryGetValue(enrolledCourseId, out var enrolledCourse))
            {
                invalidTitles.Add(enrolledCourse.Title);
            }
        }

        if (invalidTitles.Count > 0)
        {
            var distinctTitles = invalidTitles.Distinct().ToList();
            return new Response(
                ResponseCode.UnprocessableEntity,
                $"These courses cannot be purchased: {string.Join(", ", distinctTitles)}.");
        }

        var purchasableCourses = cartToCheckout.Items
            .Select(item => coursesById[item.CourseId])
            .ToList();

        return new Response<List<CourseLookupDto>>(ResponseCode.Success, purchasableCourses);
    }

    private async Task<IServiceResponse> RecordFailedPaymentAsync(
        Cart cartToCheckout,
        List<CourseLookupDto> purchasableCourses,
        string failureReason,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var failedOrder = await BuildFailedOrderAsync(cartToCheckout, purchasableCourses, failureReason, cancellationToken);
        await _eventPublisher.PublishAsync(
            new OrderPaymentFailed(
                failedOrder.Id,
                failedOrder.OrderNumber,
                failedOrder.UserId,
                failedOrder.UserEmail,
                failureReason),
            cancellationToken);
        await _orderRepository.AddAsync(failedOrder, cancellationToken);

        var orderResponse = new Response<OrderDto>(ResponseCode.UnprocessableEntity, _mapper.Map<OrderDto>(failedOrder), "Payment failed.");
        await StoreIdempotencyResponseAsync(_userUtility.GetUserId(), idempotencyKey, orderResponse, cancellationToken);

        _orderingMetrics.RecordPaymentFailed();
        _logger.LogInformation(
            "Checkout payment failed. OrderId: {OrderId} OrderNumber: {OrderNumber} Reason: {Reason}",
            failedOrder.Id,
            failedOrder.OrderNumber,
            failureReason);

        return orderResponse;
    }

    private async Task<Order> BuildPaidOrderAsync(Cart cartToCheckout, List<CourseLookupDto> purchasableCourses, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var sequence = await _orderRepository.CountForYearAsync(year, cancellationToken) + 1;

        return new Order
        {
            Id = Guid.CreateVersion7(),
            OrderNumber = _orderNumberFormatter.Format(year, sequence),
            UserId = cartToCheckout.UserId,
            UserEmail = _userUtility.GetUserEmail() ?? string.Empty,
            UserFullName = _userUtility.GetFullName() ?? string.Empty,
            Status = OrderStatus.Paid,
            TotalAmount = purchasableCourses.Sum(course => course.Price),
            PaidAt = DateTime.UtcNow,
            Items = purchasableCourses.Select(course => new OrderItem
            {
                CourseId = course.Id,
                Title = course.Title,
                Price = course.Price,
                InstructorId = course.InstructorId
            }).ToList()
        };
    }

    private async Task<Order> BuildFailedOrderAsync(Cart cartToCheckout, List<CourseLookupDto> purchasableCourses, string failureReason, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var sequence = await _orderRepository.CountForYearAsync(year, cancellationToken) + 1;

        return new Order
        {
            Id = Guid.CreateVersion7(),
            OrderNumber = _orderNumberFormatter.Format(year, sequence),
            UserId = cartToCheckout.UserId,
            UserEmail = _userUtility.GetUserEmail() ?? string.Empty,
            UserFullName = _userUtility.GetFullName() ?? string.Empty,
            Status = OrderStatus.PaymentFailed,
            TotalAmount = purchasableCourses.Sum(course => course.Price),
            FailureReason = failureReason,
            Items = purchasableCourses.Select(course => new OrderItem
            {
                CourseId = course.Id,
                Title = course.Title,
                Price = course.Price,
                InstructorId = course.InstructorId
            }).ToList()
        };
    }

    private static List<Enrollment> BuildEnrollments(Order paidOrder)
    {
        return paidOrder.Items.Select(item => new Enrollment
        {
            UserId = paidOrder.UserId,
            CourseId = item.CourseId,
            OrderId = paidOrder.Id
        }).ToList();
    }

    private static OrderCompleted BuildOrderCompletedEvent(Order paidOrder)
    {
        return new OrderCompleted(
            paidOrder.Id,
            paidOrder.OrderNumber,
            paidOrder.UserId,
            paidOrder.UserEmail,
            paidOrder.UserFullName,
            paidOrder.Items.Select(item => new OrderCompletedItem(item.CourseId, item.Title, item.Price, item.InstructorId)).ToList(),
            paidOrder.TotalAmount);
    }

    private async Task<IServiceResponse?> TryGetStoredResponseAsync(Guid userId, string idempotencyKey, CancellationToken cancellationToken)
    {
        var existingRecord = await _idempotencyRecordRepository.GetByKeyAsync(userId, idempotencyKey, cancellationToken);
        if (existingRecord is null)
        {
            return null;
        }

        var storedOrder = JsonSerializer.Deserialize<OrderDto>(existingRecord.ResponseBody, _idempotencyJsonOptions);
        if (storedOrder is null)
        {
            return new Response(ResponseCode.Fail, "Stored checkout response could not be restored.");
        }

        return new Response<OrderDto>((ResponseCode)existingRecord.ResponseCode, storedOrder, "Checkout result replayed.");
    }

    private async Task StoreIdempotencyResponseAsync(Guid userId, string idempotencyKey, Response<OrderDto> orderResponse, CancellationToken cancellationToken)
    {
        var record = new IdempotencyRecord
        {
            Key = idempotencyKey,
            UserId = userId,
            ResponseCode = (int)orderResponse.ResponseCode,
            ResponseBody = JsonSerializer.Serialize(orderResponse.Data, _idempotencyJsonOptions)
        };

        await _idempotencyRecordRepository.AddAsync(record, cancellationToken);
    }
}
