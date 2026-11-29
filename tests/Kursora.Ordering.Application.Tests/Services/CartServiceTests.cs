using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Ordering.Application.Dtos.CartDtos;
using Kursora.Ordering.Application.Dtos.CatalogDtos;
using Kursora.Ordering.Application.Interfaces.Infrastructure;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Mappings;
using Kursora.Ordering.Application.Services;
using Kursora.Ordering.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Ordering.Application.Tests.Services;

public class CartServiceTests
{
    private readonly Mock<ICartRepository> _cartRepository = new();
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<ICatalogClient> _catalogClient = new();
    private readonly Mock<IValidator<AddCartItemRequest>> _addItemValidator = new();
    private readonly Mock<ILogger<CartService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly IMapper _mapper;
    private readonly CartService _sut;
    private readonly Guid _userId = Guid.CreateVersion7();

    public CartServiceTests()
    {
        _mapper = new MapperConfiguration(configuration => configuration.AddProfile<CartProfile>()).CreateMapper();
        _userUtility.Setup(utility => utility.GetUserId()).Returns(_userId);
        _addItemValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<AddCartItemRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _sut = new CartService(
            _cartRepository.Object,
            _enrollmentRepository.Object,
            _catalogClient.Object,
            _addItemValidator.Object,
            _mapper,
            _userUtility.Object,
            _logger.Object);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        _addItemValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<AddCartItemRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new List<ValidationFailure>
            {
                new("CourseId", "Course id is required.")
            }));

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnServiceUnavailable_WhenCatalogIsDown()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        _catalogClient
            .Setup(client => client.LookupCoursesAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response(ResponseCode.ServiceUnavailable, "Course catalog is temporarily unavailable."));

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.ServiceUnavailable);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnNotFound_WhenCourseMissingFromLookup()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>());

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnUnprocessableEntity_WhenCourseIsNotPublished()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>
        {
            CreateLookup(courseId, "Draft", Guid.CreateVersion7())
        });
        SetupNoEnrollment(courseId);

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnUnprocessableEntity_WhenCourseIsOwn()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>
        {
            CreateLookup(courseId, "Published", _userId)
        });
        SetupNoEnrollment(courseId);

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnUnprocessableEntity_WhenAlreadyEnrolled()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>
        {
            CreateLookup(courseId, "Published", Guid.CreateVersion7())
        });
        _enrollmentRepository
            .Setup(repository => repository.GetEnrolledCourseIdsAsync(_userId, It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { courseId });

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnConflict_WhenCourseAlreadyInCart()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>
        {
            CreateLookup(courseId, "Published", Guid.CreateVersion7())
        });
        SetupNoEnrollment(courseId);
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cart
            {
                Id = Guid.CreateVersion7(),
                UserId = _userId,
                Items = new List<CartItem>
                {
                    new() { CourseId = courseId, Title = "Existing", Price = 10m, InstructorId = Guid.CreateVersion7() }
                }
            });

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnUnprocessableEntity_WhenCartIsFull()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>
        {
            CreateLookup(courseId, "Published", Guid.CreateVersion7())
        });
        SetupNoEnrollment(courseId);

        var fullCartItems = Enumerable.Range(0, 20)
            .Select(_ => new CartItem
            {
                CourseId = Guid.CreateVersion7(),
                Title = "Item",
                Price = 10m,
                InstructorId = Guid.CreateVersion7()
            })
            .ToList();

        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cart
            {
                Id = Guid.CreateVersion7(),
                UserId = _userId,
                Items = fullCartItems
            });

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task AddItemAsync_ShouldReturnCreated_WhenCourseCanBeAdded()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        var instructorId = Guid.CreateVersion7();
        SetupLookup(new List<CourseLookupDto>
        {
            CreateLookup(courseId, "Published", instructorId, "Docker Basics", 99.99m)
        });
        SetupNoEnrollment(courseId);
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);
        _cartRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart cart, CancellationToken _) => cart);

        // Act
        var serviceResponse = await _sut.AddItemAsync(new AddCartItemRequest { CourseId = courseId }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        var createdResponse = serviceResponse.Should().BeOfType<Response<CartDto>>().Subject;
        createdResponse.Data!.Items.Should().ContainSingle(item => item.CourseId == courseId && item.Price == 99.99m);
    }

    [Fact]
    public async Task RemoveForUserAsync_ShouldReturnSuccess_WhenCartMissing()
    {
        // Arrange
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        // Act
        var serviceResponse = await _sut.RemoveForUserAsync(_userId, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
    }

    [Fact]
    public async Task RemoveForUserAsync_ShouldDeleteCart_WhenCartExists()
    {
        // Arrange
        var cart = CreateCartWithItems(2);
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        // Act
        var serviceResponse = await _sut.RemoveForUserAsync(_userId, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _cartRepository.Verify(repository => repository.DeleteAsync(cart, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnEmptyCart_WhenCartMissing()
    {
        // Arrange
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        // Act
        var serviceResponse = await _sut.GetAsync(CancellationToken.None);

        // Assert
        var cartResponse = serviceResponse.Should().BeOfType<Response<CartDto>>().Subject;
        cartResponse.Data!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_ShouldReturnItemsAndTotal_WhenCartHasItems()
    {
        // Arrange
        var cart = CreateCartWithItems(2);
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        // Act
        var serviceResponse = await _sut.GetAsync(CancellationToken.None);

        // Assert
        var cartResponse = serviceResponse.Should().BeOfType<Response<CartDto>>().Subject;
        cartResponse.Data!.Items.Should().HaveCount(2);
        cartResponse.Data.TotalAmount.Should().Be(20m);
    }

    [Fact]
    public async Task RemoveItemAsync_ShouldReturnNotFound_WhenCartMissing()
    {
        // Arrange
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        // Act
        var serviceResponse = await _sut.RemoveItemAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task RemoveItemAsync_ShouldReturnNotFound_WhenItemNotInCart()
    {
        // Arrange
        var cart = CreateCartWithItems(1);
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        // Act
        var serviceResponse = await _sut.RemoveItemAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task RemoveItemAsync_ShouldReturnNoContent_WhenItemInCart()
    {
        // Arrange
        var cart = CreateCartWithItems(2);
        var courseIdToRemove = cart.Items[0].CourseId;
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        // Act
        var serviceResponse = await _sut.RemoveItemAsync(courseIdToRemove, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        cart.Items[0].IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task ClearAsync_ShouldReturnNoContent_WhenCartMissing()
    {
        // Arrange
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        // Act
        var serviceResponse = await _sut.ClearAsync(CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
    }

    [Fact]
    public async Task ClearAsync_ShouldSoftDeleteAllItems_WhenCartHasItems()
    {
        // Arrange
        var cart = CreateCartWithItems(3);
        _cartRepository
            .Setup(repository => repository.GetWithItemsAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        // Act
        var serviceResponse = await _sut.ClearAsync(CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        cart.Items.Should().OnlyContain(cartItem => cartItem.IsDeleted);
    }

    private Cart CreateCartWithItems(int itemCount)
    {
        var cartItems = Enumerable.Range(0, itemCount)
            .Select(itemIndex => new CartItem
            {
                CourseId = Guid.CreateVersion7(),
                Title = $"Item {itemIndex}",
                Price = 10m,
                InstructorId = Guid.CreateVersion7()
            })
            .ToList();

        return new Cart
        {
            Id = Guid.CreateVersion7(),
            UserId = _userId,
            Items = cartItems
        };
    }

    private void SetupLookup(List<CourseLookupDto> courses)
    {
        _catalogClient
            .Setup(client => client.LookupCoursesAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Response<List<CourseLookupDto>>(ResponseCode.Success, courses));
    }

    private void SetupNoEnrollment(Guid courseId)
    {
        _enrollmentRepository
            .Setup(repository => repository.GetEnrolledCourseIdsAsync(_userId, It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());
    }

    private static CourseLookupDto CreateLookup(
        Guid courseId,
        string status,
        Guid instructorId,
        string title = "Course",
        decimal price = 49m)
    {
        return new CourseLookupDto
        {
            Id = courseId,
            Title = title,
            Price = price,
            Status = status,
            InstructorId = instructorId
        };
    }
}
