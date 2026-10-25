using AutoMapper;
using FluentAssertions;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Application.Services;
using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class CoursePublishingServiceTests
{
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<IEventPublisher> _eventPublisher = new();
    private readonly Mock<ICacheService> _cacheService = new();
    private readonly Mock<ILogger<CoursePublishingService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly IMapper _mapper;
    private readonly CoursePublishingService _sut;
    private readonly Guid _instructorId = Guid.CreateVersion7();

    public CoursePublishingServiceTests()
    {
        _mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<CourseProfile>();
            configuration.AddProfile<CategoryProfile>();
        }).CreateMapper();

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_instructorId);
        _userUtility.Setup(utility => utility.GetUserEmail()).Returns("ayse.instructor@kursora.dev");
        _cacheService
            .Setup(cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new CoursePublishingService(
            _courseRepository.Object,
            _eventPublisher.Object,
            _cacheService.Object,
            _mapper,
            _logger.Object,
            _userUtility.Object);
    }

    [Fact]
    public async Task PublishAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        _courseRepository.Setup(repository => repository.GetWithCurriculumAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);

        // Act
        var serviceResponse = await _sut.PublishAsync(courseId, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task PublishAsync_ShouldReturnForbidden_WhenCallerIsNotOwner()
    {
        // Arrange
        var courseToPublish = CreateDraftCourseWithCurriculum(Guid.CreateVersion7());
        _courseRepository
            .Setup(repository => repository.GetWithCurriculumAsync(courseToPublish.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToPublish);

        // Act
        var serviceResponse = await _sut.PublishAsync(courseToPublish.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task PublishAsync_ShouldReturnUnprocessableEntity_WhenCourseIsNotDraft()
    {
        // Arrange
        var courseToPublish = CreateDraftCourseWithCurriculum(_instructorId);
        courseToPublish.Status = CourseStatus.Published;
        _courseRepository
            .Setup(repository => repository.GetWithCurriculumAsync(courseToPublish.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToPublish);

        // Act
        var serviceResponse = await _sut.PublishAsync(courseToPublish.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
        serviceResponse.Message.Should().Contain("draft");
    }

    [Fact]
    public async Task PublishAsync_ShouldReturnUnprocessableEntity_WhenCourseHasNoSections()
    {
        // Arrange
        var courseToPublish = CreateDraftCourseWithCurriculum(_instructorId);
        courseToPublish.Sections.Clear();
        _courseRepository
            .Setup(repository => repository.GetWithCurriculumAsync(courseToPublish.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToPublish);

        // Act
        var serviceResponse = await _sut.PublishAsync(courseToPublish.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task PublishAsync_ShouldReturnUnprocessableEntity_WhenSectionHasNoLessons()
    {
        // Arrange
        var courseToPublish = CreateDraftCourseWithCurriculum(_instructorId);
        courseToPublish.Sections.First().Lessons.Clear();
        _courseRepository
            .Setup(repository => repository.GetWithCurriculumAsync(courseToPublish.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToPublish);

        // Act
        var serviceResponse = await _sut.PublishAsync(courseToPublish.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.UnprocessableEntity);
    }

    [Fact]
    public async Task PublishAsync_ShouldReturnSuccess_WhenPublishRulesPass()
    {
        // Arrange
        var courseToPublish = CreateDraftCourseWithCurriculum(_instructorId);
        _courseRepository
            .Setup(repository => repository.GetWithCurriculumAsync(courseToPublish.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToPublish);
        _courseRepository
            .Setup(repository => repository.UpdateAsync(courseToPublish, It.IsAny<CancellationToken>()))
            .ReturnsAsync(courseToPublish);

        // Act
        var serviceResponse = await _sut.PublishAsync(courseToPublish.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        courseToPublish.Status.Should().Be(CourseStatus.Published);
        courseToPublish.PublishedAt.Should().NotBeNull();
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<CoursePublished>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _courseRepository.Verify(
            repository => repository.UpdateAsync(courseToPublish, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static Course CreateDraftCourseWithCurriculum(Guid instructorId)
    {
        var courseId = Guid.CreateVersion7();
        return new Course
        {
            Id = courseId,
            Title = "Intro to C#",
            Slug = "intro-to-c",
            InstructorId = instructorId,
            InstructorName = "Ayse Instructor",
            Status = CourseStatus.Draft,
            Price = 99,
            CategoryId = Guid.CreateVersion7(),
            Sections =
            {
                new Section
                {
                    Id = Guid.CreateVersion7(),
                    CourseId = courseId,
                    Title = "Getting started",
                    Order = 1,
                    Lessons =
                    {
                        new Lesson
                        {
                            Id = Guid.CreateVersion7(),
                            Title = "Hello World",
                            DurationMinutes = 10,
                            Order = 1
                        }
                    }
                }
            }
        };
    }
}
