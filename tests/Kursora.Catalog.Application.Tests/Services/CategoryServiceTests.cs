using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Catalog.Application.Dtos.CategoryDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Application.Services;
using Kursora.Catalog.Application.Settings;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Responses;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class CategoryServiceTests
{
    private readonly Mock<IGenericRepository<Category>> _categoryRepository = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICacheService> _cacheService = new();
    private readonly Mock<IValidator<CreateCategoryRequest>> _createValidator = new();
    private readonly Mock<ILogger<CategoryService>> _logger = new();
    private readonly Mock<IOptionsMonitor<CatalogCacheSettings>> _catalogCacheSettings = new();
    private readonly IMapper _mapper;
    private readonly CategoryService _sut;

    public CategoryServiceTests()
    {
        _mapper = new MapperConfiguration(configuration => configuration.AddProfile<CategoryProfile>()).CreateMapper();
        _catalogCacheSettings.Setup(settings => settings.CurrentValue).Returns(new CatalogCacheSettings());
        _cacheService
            .Setup(cache => cache.GetOrCreateAsync(
                It.IsAny<string>(),
                It.IsAny<Func<CancellationToken, Task<PaginatedResponse<CategoryDto>>>>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns((string _, Func<CancellationToken, Task<PaginatedResponse<CategoryDto>>> factory, TimeSpan _, List<string> _, CancellationToken cancellationToken) => factory(cancellationToken));
        _cacheService
            .Setup(cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new CategoryService(
            _categoryRepository.Object,
            _courseRepository.Object,
            _cacheService.Object,
            _createValidator.Object,
            _mapper,
            _logger.Object,
            _catalogCacheSettings.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = new CreateCategoryRequest { Name = string.Empty };
        _createValidator.Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[]
            {
                new ValidationFailure(nameof(CreateCategoryRequest.Name), "Name is required.")
            }));

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
        serviceResponse.Message.Should().Contain("Name is required.");
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnConflict_WhenSlugAlreadyExists()
    {
        // Arrange
        var request = new CreateCategoryRequest { Name = "Programming" };
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _categoryRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnCreated_WhenRequestIsValid()
    {
        // Arrange
        var request = new CreateCategoryRequest { Name = "Programming" };
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _categoryRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _categoryRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category category, CancellationToken _) =>
            {
                category.Id = Guid.CreateVersion7();
                return category;
            });

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        var createdResponse = serviceResponse.Should().BeOfType<Response<CategoryDto>>().Subject;
        createdResponse.Data.Should().NotBeNull();
        createdResponse.Data!.Name.Should().Be("Programming");
        createdResponse.Data.Slug.Should().Be("programming");
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnBadRequest_WhenNameProducesNoSlug()
    {
        // Arrange
        var request = new CreateCategoryRequest { Name = "!!!" };
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
        serviceResponse.Message.Should().Contain("slug");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = new UpdateCategoryRequest { Name = string.Empty };

        // Act
        var serviceResponse = await _sut.UpdateAsync(Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnConflict_WhenSlugBelongsToAnotherCategory()
    {
        // Arrange
        var request = new UpdateCategoryRequest { Name = "Design" };
        var categoryToUpdate = new Category { Id = Guid.CreateVersion7(), Name = "Art", Slug = "art" };
        _categoryRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(categoryToUpdate);
        _categoryRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var serviceResponse = await _sut.UpdateAsync(categoryToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnSuccess_WhenCategoryExistsAndSlugIsFree()
    {
        // Arrange
        var request = new UpdateCategoryRequest { Name = "Design" };
        var categoryToUpdate = new Category { Id = Guid.CreateVersion7(), Name = "Art", Slug = "art" };
        _categoryRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(categoryToUpdate);
        _categoryRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _categoryRepository
            .Setup(repository => repository.UpdateAsync(categoryToUpdate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(categoryToUpdate);

        // Act
        var serviceResponse = await _sut.UpdateAsync(categoryToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        categoryToUpdate.Slug.Should().Be("design");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var request = new UpdateCategoryRequest { Name = "Design" };
        var categoryId = Guid.CreateVersion7();
        _categoryRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        // Act
        var serviceResponse = await _sut.UpdateAsync(categoryId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var categoryId = Guid.CreateVersion7();
        _categoryRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        // Act
        var serviceResponse = await _sut.DeleteAsync(categoryId, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnConflict_WhenCategoryHasCourses()
    {
        // Arrange
        var categoryToDelete = new Category
        {
            Id = Guid.CreateVersion7(),
            Name = "Programming",
            Slug = "programming"
        };
        _categoryRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(categoryToDelete);
        _courseRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        // Act
        var serviceResponse = await _sut.DeleteAsync(categoryToDelete.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNoContent_WhenCategoryExistsWithoutCourses()
    {
        // Arrange
        var categoryToDelete = new Category
        {
            Id = Guid.CreateVersion7(),
            Name = "Programming",
            Slug = "programming"
        };
        _categoryRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(categoryToDelete);
        _courseRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var serviceResponse = await _sut.DeleteAsync(categoryToDelete.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        _categoryRepository.Verify(repository => repository.DeleteAsync(categoryToDelete, It.IsAny<CancellationToken>()), Times.Once);
    }
}
