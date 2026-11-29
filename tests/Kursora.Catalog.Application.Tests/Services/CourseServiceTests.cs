using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Application.Services;
using Kursora.Catalog.Application.Settings;
using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class CourseServiceTests
{
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICacheService> _cacheService = new();
    private readonly Mock<IValidator<CreateCourseRequest>> _createValidator = new();
    private readonly Mock<ILogger<CourseService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly Mock<IOptionsMonitor<CatalogCacheSettings>> _catalogCacheSettings = new();
    private readonly IMapper _mapper;
    private readonly CourseService _sut;
    private readonly Guid _instructorId = Guid.CreateVersion7();

    public CourseServiceTests()
    {
        _mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<CourseProfile>();
            configuration.AddProfile<CategoryProfile>();
        }).CreateMapper();

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_instructorId);
        _userUtility.Setup(utility => utility.GetUserName()).Returns("Ayse Instructor");
        _userUtility.Setup(utility => utility.GetFullName()).Returns("Ayse Instructor");
        _userUtility.Setup(utility => utility.IsAuthenticated).Returns(true);
        _userUtility.Setup(utility => utility.IsInRole(RoleConstants.Admin)).Returns(false);
        _catalogCacheSettings.Setup(settings => settings.CurrentValue).Returns(new CatalogCacheSettings());
        SetupPassthroughCache();

        _sut = new CourseService(
            _courseRepository.Object,
            _cacheService.Object,
            _createValidator.Object,
            _mapper,
            _logger.Object,
            _userUtility.Object,
            _catalogCacheSettings.Object);
    }

    private void SetupPassthroughCache()
    {
        _cacheService
            .Setup(cache => cache.GetOrCreateAsync(
                It.IsAny<string>(),
                It.IsAny<Func<CancellationToken, Task<CourseDetailDto?>>>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns((string _, Func<CancellationToken, Task<CourseDetailDto?>> factory, TimeSpan _, List<string> _, CancellationToken cancellationToken) => factory(cancellationToken));

        _cacheService
            .Setup(cache => cache.GetOrCreateAsync(
                It.IsAny<string>(),
                It.IsAny<Func<CancellationToken, Task<PaginatedResponse<CourseSummaryDto>>>>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns((string _, Func<CancellationToken, Task<PaginatedResponse<CourseSummaryDto>>> factory, TimeSpan _, List<string> _, CancellationToken cancellationToken) => factory(cancellationToken));

        _cacheService
            .Setup(cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task SearchAsync_ShouldReturnBadRequest_WhenMinPriceIsGreaterThanMaxPrice()
    {
        // Arrange
        var request = new CourseSearchRequest
        {
            MinPrice = 100,
            MaxPrice = 50
        };

        // Act
        var serviceResponse = await _sut.SearchAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = new CreateCourseRequest { Title = string.Empty };
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[]
            {
                new ValidationFailure(nameof(CreateCourseRequest.Title), "Title is required.")
            }));

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var request = CreateValidRequest();
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnCreated_WhenRequestIsValid()
    {
        // Arrange
        var request = CreateValidRequest();
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _courseRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _courseRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course course, CancellationToken _) =>
            {
                course.Id = Guid.CreateVersion7();
                return course;
            });

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        var createdResponse = serviceResponse.Should().BeOfType<Response<CourseDetailDto>>().Subject;
        createdResponse.Data.Should().NotBeNull();
        createdResponse.Data!.Title.Should().Be(request.Title);
        createdResponse.Data.Status.Should().Be(CourseStatus.Draft.ToString());
        createdResponse.Data.InstructorId.Should().Be(_instructorId);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnForbidden_WhenCallerIsNotOwner()
    {
        // Arrange
        var request = new UpdateCourseRequest
        {
            Title = "Updated",
            ShortDescription = "Short",
            Description = "Long description",
            Price = 49,
            Level = CourseLevel.Beginner,
            CategoryId = Guid.CreateVersion7()
        };
        var courseToUpdate = new Course
        {
            Id = Guid.CreateVersion7(),
            InstructorId = Guid.CreateVersion7(),
            Status = CourseStatus.Draft,
            Title = "Original",
            Slug = "original"
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToUpdate);

        // Act
        var serviceResponse = await _sut.UpdateAsync(courseToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task ArchiveAsync_ShouldReturnUnprocessableEntity_WhenCourseIsNotPublished()
    {
        // Arrange
        var draftCourse = new Course
        {
            Id = Guid.CreateVersion7(),
            InstructorId = _instructorId,
            Status = CourseStatus.Draft,
            Title = "Draft",
            Slug = "draft"
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(draftCourse);

        // Act
        var serviceResponse = await _sut.ArchiveAsync(draftCourse.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task ArchiveAsync_ShouldReturnSuccess_WhenCourseIsPublishedAndOwned()
    {
        // Arrange
        var publishedCourse = new Course
        {
            Id = Guid.CreateVersion7(),
            InstructorId = _instructorId,
            Status = CourseStatus.Published,
            Title = "Published",
            Slug = "published",
            CategoryId = Guid.CreateVersion7()
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(publishedCourse);
        _courseRepository
            .Setup(repository => repository.UpdateAsync(publishedCourse, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publishedCourse);

        // Act
        var serviceResponse = await _sut.ArchiveAsync(publishedCourse.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        publishedCourse.Status.Should().Be(CourseStatus.Archived);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnUnprocessableEntity_WhenCourseIsNotDraft()
    {
        // Arrange
        var publishedCourse = new Course
        {
            Id = Guid.CreateVersion7(),
            InstructorId = _instructorId,
            Status = CourseStatus.Published,
            Title = "Published",
            Slug = "published"
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(publishedCourse);

        // Act
        var serviceResponse = await _sut.DeleteAsync(publishedCourse.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNoContent_WhenDraftIsOwned()
    {
        // Arrange
        var draftCourse = new Course
        {
            Id = Guid.CreateVersion7(),
            InstructorId = _instructorId,
            Status = CourseStatus.Draft,
            Title = "Draft",
            Slug = "draft"
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(draftCourse);

        // Act
        var serviceResponse = await _sut.DeleteAsync(draftCourse.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        _courseRepository.Verify(
            repository => repository.HardDeleteAsync(draftCourse, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnBadRequest_WhenTitleProducesNoSlug()
    {
        // Arrange
        var request = CreateValidRequest();
        request.Title = "!!!";
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
        serviceResponse.Message.Should().Contain("slug");
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnConflict_WhenSlugAlreadyExists()
    {
        // Arrange
        var request = CreateValidRequest();
        _createValidator
            .Setup(validator => validator.ValidateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _courseRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = CreateValidUpdateRequest();
        request.Title = string.Empty;

        // Act
        var serviceResponse = await _sut.UpdateAsync(Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        var request = CreateValidUpdateRequest();
        SetupCourseLookup(null);

        // Act
        var serviceResponse = await _sut.UpdateAsync(Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var request = CreateValidUpdateRequest();
        var courseToUpdate = CreateCourse(_instructorId, CourseStatus.Draft);
        SetupCourseLookup(courseToUpdate);
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var serviceResponse = await _sut.UpdateAsync(courseToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Category");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnConflict_WhenDraftSlugAlreadyExists()
    {
        // Arrange
        var request = CreateValidUpdateRequest();
        var courseToUpdate = CreateCourse(_instructorId, CourseStatus.Draft);
        SetupCourseLookup(courseToUpdate);
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _courseRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var serviceResponse = await _sut.UpdateAsync(courseToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnSuccess_WhenDraftIsOwnedAndSlugIsFree()
    {
        // Arrange
        var request = CreateValidUpdateRequest();
        var courseToUpdate = CreateCourse(_instructorId, CourseStatus.Draft);
        SetupCourseLookup(courseToUpdate);
        _courseRepository
            .Setup(repository => repository.CategoryExistsAsync(request.CategoryId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _courseRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _courseRepository
            .Setup(repository => repository.UpdateAsync(courseToUpdate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToUpdate);

        // Act
        var serviceResponse = await _sut.UpdateAsync(courseToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        courseToUpdate.Slug.Should().Be("updated-course");
    }

    [Fact]
    public async Task ArchiveAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        SetupCourseLookup(null);

        // Act
        var serviceResponse = await _sut.ArchiveAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task ArchiveAsync_ShouldReturnForbidden_WhenCallerIsNotOwnerOrAdmin()
    {
        // Arrange
        var foreignCourse = CreateCourse(Guid.CreateVersion7(), CourseStatus.Published);
        SetupCourseLookup(foreignCourse);

        // Act
        var serviceResponse = await _sut.ArchiveAsync(foreignCourse.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        SetupCourseLookup(null);

        // Act
        var serviceResponse = await _sut.DeleteAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnForbidden_WhenCallerIsNotOwnerOrAdmin()
    {
        // Arrange
        var foreignCourse = CreateCourse(Guid.CreateVersion7(), CourseStatus.Draft);
        SetupCourseLookup(foreignCourse);

        // Act
        var serviceResponse = await _sut.DeleteAsync(foreignCourse.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    private void SetupCourseLookup(Course? course)
    {
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
    }

    private static Course CreateCourse(Guid instructorId, CourseStatus status)
    {
        return new Course
        {
            Id = Guid.CreateVersion7(),
            InstructorId = instructorId,
            Status = status,
            Title = "Original",
            Slug = "original",
            CategoryId = Guid.CreateVersion7()
        };
    }

    private static UpdateCourseRequest CreateValidUpdateRequest()
    {
        return new UpdateCourseRequest
        {
            Title = "Updated Course",
            ShortDescription = "Short",
            Description = "Long description",
            Price = 49,
            Level = CourseLevel.Beginner,
            CategoryId = Guid.CreateVersion7()
        };
    }

    private static CreateCourseRequest CreateValidRequest()
    {
        return new()
        {
            Title = "Intro to C#",
            ShortDescription = "Learn C# basics",
            Description = "A complete introduction to the C# language for beginners.",
            Price = 99,
            Level = CourseLevel.Beginner,
            CategoryId = Guid.CreateVersion7()
        };
    }
}
