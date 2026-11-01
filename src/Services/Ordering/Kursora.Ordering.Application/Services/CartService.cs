using AutoMapper;
using FluentValidation;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Ordering.Application.Dtos.CartDtos;
using Kursora.Ordering.Application.Dtos.CatalogDtos;
using Kursora.Ordering.Application.Interfaces.Infrastructure;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Interfaces.Services;
using Kursora.Ordering.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Kursora.Ordering.Application.Services;

public class CartService : ICartService
{
    private const int _maxCartItems = 20;
    private const string _publishedStatus = "Published";

    private readonly ICartRepository _cartRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly ICatalogClient _catalogClient;
    private readonly IValidator<AddCartItemRequest> _addItemValidator;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<CartService> _logger;

    public CartService(
        ICartRepository cartRepository,
        IEnrollmentRepository enrollmentRepository,
        ICatalogClient catalogClient,
        IValidator<AddCartItemRequest> addItemValidator,
        IMapper mapper,
        UserUtility userUtility,
        ILogger<CartService> logger)
    {
        _cartRepository = cartRepository;
        _enrollmentRepository = enrollmentRepository;
        _catalogClient = catalogClient;
        _addItemValidator = addItemValidator;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> GetAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var cart = await _cartRepository.GetWithItemsAsync(currentUserId, cancellationToken);
        if (cart is null)
        {
            return new Response<CartDto>(ResponseCode.Success, new CartDto { UserId = currentUserId, Items = new List<CartItemDto>() }, "Cart retrieved.");
        }

        return new Response<CartDto>(ResponseCode.Success, _mapper.Map<CartDto>(cart), "Cart retrieved.");
    }

    public async Task<IServiceResponse> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _addItemValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var currentUserId = _userUtility.GetUserId();
        var lookupResponse = await _catalogClient.LookupCoursesAsync(new List<Guid> { request.CourseId }, cancellationToken);
        if (lookupResponse is not Response<List<CourseLookupDto>> { Data: { } lookedUpCourses })
        {
            return lookupResponse;
        }

        var courseToAdd = lookedUpCourses.FirstOrDefault(course => course.Id == request.CourseId);
        if (courseToAdd is null)
        {
            return new Response(ResponseCode.NotFound, "Course not found.");
        }

        if (!string.Equals(courseToAdd.Status, _publishedStatus, StringComparison.Ordinal))
        {
            return new Response(ResponseCode.UnprocessableEntity, "Only published courses can be added to the cart.");
        }

        if (courseToAdd.InstructorId == currentUserId)
        {
            return new Response(ResponseCode.UnprocessableEntity, "You cannot add your own course to the cart.");
        }

        var enrolledCourseIds = await _enrollmentRepository.GetEnrolledCourseIdsAsync(currentUserId, new List<Guid> { request.CourseId }, cancellationToken);
        if (enrolledCourseIds.Contains(request.CourseId))
        {
            return new Response(ResponseCode.UnprocessableEntity, "You are already enrolled in this course.");
        }

        var cart = await _cartRepository.GetWithItemsAsync(currentUserId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart
            {
                UserId = currentUserId,
                Items = new List<CartItem>()
            };
        }

        var isAlreadyInCart = cart.Items.Any(item => item.CourseId == request.CourseId);
        if (isAlreadyInCart)
        {
            return new Response(ResponseCode.Conflict, "This course is already in your cart.");
        }

        if (cart.Items.Count >= _maxCartItems)
        {
            return new Response(ResponseCode.UnprocessableEntity, "Cart cannot contain more than 20 items.");
        }

        cart.Items.Add(new CartItem
        {
            CourseId = courseToAdd.Id,
            Title = courseToAdd.Title,
            Price = courseToAdd.Price,
            InstructorId = courseToAdd.InstructorId,
            ThumbnailUrl = courseToAdd.ThumbnailUrl
        });

        if (cart.Id == Guid.Empty)
        {
            await _cartRepository.AddAsync(cart, cancellationToken);
        }
        else
        {
            await _cartRepository.UpdateAsync(cart, cancellationToken);
        }

        _logger.LogInformation("Cart item added. UserId: {UserId} CourseId: {CourseId}", currentUserId, request.CourseId);

        return new Response<CartDto>(ResponseCode.Created, _mapper.Map<CartDto>(cart), "Course added to cart.");
    }

    public async Task<IServiceResponse> RemoveItemAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var cart = await _cartRepository.GetWithItemsAsync(currentUserId, cancellationToken);
        if (cart is null)
        {
            return new Response(ResponseCode.NotFound, "Cart item not found.");
        }

        var itemToRemove = cart.Items.FirstOrDefault(item => item.CourseId == courseId);
        if (itemToRemove is null)
        {
            return new Response(ResponseCode.NotFound, "Cart item not found.");
        }

        itemToRemove.IsDeleted = true;
        await _cartRepository.UpdateAsync(cart, cancellationToken);

        _logger.LogInformation("Cart item removed. UserId: {UserId} CourseId: {CourseId}", currentUserId, courseId);

        return new Response(ResponseCode.NoContent, "Cart item removed.");
    }

    public async Task<IServiceResponse> ClearAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var cart = await _cartRepository.GetWithItemsAsync(currentUserId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
        {
            return new Response(ResponseCode.NoContent, "Cart cleared.");
        }

        foreach (var cartItem in cart.Items)
        {
            cartItem.IsDeleted = true;
        }

        await _cartRepository.UpdateAsync(cart, cancellationToken);

        _logger.LogInformation("Cart cleared. UserId: {UserId}", currentUserId);

        return new Response(ResponseCode.NoContent, "Cart cleared.");
    }

    public async Task<IServiceResponse> RemoveForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetWithItemsAsync(userId, cancellationToken);
        if (cart is null)
        {
            return new Response(ResponseCode.Success, "Cart already absent for user.");
        }

        foreach (var cartItem in cart.Items)
        {
            cartItem.IsDeleted = true;
        }

        await _cartRepository.DeleteAsync(cart, cancellationToken);

        _logger.LogInformation("Cart removed for deleted user. UserId: {UserId}", userId);

        return new Response(ResponseCode.Success, "Cart removed for user.");
    }
}
