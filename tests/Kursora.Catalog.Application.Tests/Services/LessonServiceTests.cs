using AutoMapper;
using FluentAssertions;
using Kursora.Catalog.Application.Dtos.LessonDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Mappings;
using Kursora.Catalog.Application.Services;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class LessonServiceTests
{
    private readonly Mock<IGenericRepository<Lesson>> _lessonRepository = new();
    private readonly Mock<IGenericRepository<Section>> _sectionRepository = new();
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICacheService> _cacheService = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly IMapper _mapper;
    private readonly LessonService _sut;
    private readonly Guid _instructorId = Guid.CreateVersion7();
    private readonly Guid _courseId = Guid.CreateVersion7();
    private readonly Guid _sectionId = Guid.CreateVersion7();

    public LessonServiceTests()
    {
        _mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<CourseProfile>();
            configuration.AddProfile<LessonProfile>();
        }).CreateMapper();

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_instructorId);
        _cacheService
            .Setup(cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new LessonService(
            _lessonRepository.Object,
            _sectionRepository.Object,
            _courseRepository.Object,
            _cacheService.Object,
            _mapper,
            _userUtility.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnForbidden_WhenCallerIsNotOwner()
    {
        // Arrange
        var request = new CreateLessonRequest
        {
            Title = "Hello World",
            DurationMinutes = 10,
            Order = 1
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Course { Id = _courseId, InstructorId = Guid.CreateVersion7() });

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, _sectionId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnNotFound_WhenSectionIsMissing()
    {
        // Arrange
        var request = new CreateLessonRequest
        {
            Title = "Hello World",
            DurationMinutes = 10,
            Order = 1
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Course { Id = _courseId, InstructorId = _instructorId });
        _sectionRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Section, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, _sectionId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Section");
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnCreated_WhenCallerOwnsCourseAndSectionExists()
    {
        // Arrange
        var request = new CreateLessonRequest
        {
            Title = "Hello World",
            DurationMinutes = 10,
            Order = 1
        };
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Course { Id = _courseId, InstructorId = _instructorId });
        _sectionRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Section, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _lessonRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Lesson>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Lesson lesson, CancellationToken _) =>
            {
                lesson.Id = Guid.CreateVersion7();
                return lesson;
            });

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, _sectionId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = new CreateLessonRequest { Title = string.Empty, DurationMinutes = 10, Order = 1 };

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, _sectionId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        var request = new CreateLessonRequest { Title = "Hello World", DurationMinutes = 10, Order = 1 };
        SetupCourseLookup(null);

        // Act
        var serviceResponse = await _sut.CreateAsync(_courseId, _sectionId, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Course");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        var request = new UpdateLessonRequest { Title = string.Empty, DurationMinutes = 10, Order = 1 };

        // Act
        var serviceResponse = await _sut.UpdateAsync(_courseId, _sectionId, Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        var request = new UpdateLessonRequest { Title = "Renamed", DurationMinutes = 15, Order = 2 };
        SetupCourseLookup(null);

        // Act
        var serviceResponse = await _sut.UpdateAsync(_courseId, _sectionId, Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Course");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnForbidden_WhenCallerIsNotOwner()
    {
        // Arrange
        var request = new UpdateLessonRequest { Title = "Renamed", DurationMinutes = 15, Order = 2 };
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = Guid.CreateVersion7() });

        // Act
        var serviceResponse = await _sut.UpdateAsync(_courseId, _sectionId, Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenSectionIsMissing()
    {
        // Arrange
        var request = new UpdateLessonRequest { Title = "Renamed", DurationMinutes = 15, Order = 2 };
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = _instructorId });
        SetupSectionCount(0);

        // Act
        var serviceResponse = await _sut.UpdateAsync(_courseId, _sectionId, Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Section");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenLessonDoesNotBelongToSection()
    {
        // Arrange
        var request = new UpdateLessonRequest { Title = "Renamed", DurationMinutes = 15, Order = 2 };
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = _instructorId });
        SetupSectionCount(1);
        SetupLessonLookup(null);

        // Act
        var serviceResponse = await _sut.UpdateAsync(_courseId, _sectionId, Guid.CreateVersion7(), request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Lesson");
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnSuccess_WhenCallerOwnsCourseAndLessonExists()
    {
        // Arrange
        var request = new UpdateLessonRequest { Title = "Renamed", DurationMinutes = 15, Order = 2 };
        var lessonToUpdate = new Lesson { Id = Guid.CreateVersion7(), SectionId = _sectionId, Title = "Original", DurationMinutes = 10, Order = 1 };
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = _instructorId });
        SetupSectionCount(1);
        SetupLessonLookup(lessonToUpdate);
        _lessonRepository
            .Setup(repository => repository.UpdateAsync(lessonToUpdate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lessonToUpdate);

        // Act
        var serviceResponse = await _sut.UpdateAsync(_courseId, _sectionId, lessonToUpdate.Id, request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        lessonToUpdate.Title.Should().Be("Renamed");
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenCourseDoesNotExist()
    {
        // Arrange
        SetupCourseLookup(null);

        // Act
        var serviceResponse = await _sut.DeleteAsync(_courseId, _sectionId, Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Course");
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnForbidden_WhenCallerIsNotOwner()
    {
        // Arrange
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = Guid.CreateVersion7() });

        // Act
        var serviceResponse = await _sut.DeleteAsync(_courseId, _sectionId, Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenSectionIsMissing()
    {
        // Arrange
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = _instructorId });
        SetupSectionCount(0);

        // Act
        var serviceResponse = await _sut.DeleteAsync(_courseId, _sectionId, Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Section");
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenLessonDoesNotBelongToSection()
    {
        // Arrange
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = _instructorId });
        SetupSectionCount(1);
        SetupLessonLookup(null);

        // Act
        var serviceResponse = await _sut.DeleteAsync(_courseId, _sectionId, Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
        serviceResponse.Message.Should().Contain("Lesson");
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNoContent_WhenCallerOwnsCourseAndLessonExists()
    {
        // Arrange
        var lessonToDelete = new Lesson { Id = Guid.CreateVersion7(), SectionId = _sectionId, Title = "Original", DurationMinutes = 10, Order = 1 };
        SetupCourseLookup(new Course { Id = _courseId, InstructorId = _instructorId });
        SetupSectionCount(1);
        SetupLessonLookup(lessonToDelete);

        // Act
        var serviceResponse = await _sut.DeleteAsync(_courseId, _sectionId, lessonToDelete.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        _lessonRepository.Verify(repository => repository.DeleteAsync(lessonToDelete, It.IsAny<CancellationToken>()), Times.Once);
    }

    private void SetupCourseLookup(Course? course)
    {
        _courseRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Course, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);
    }

    private void SetupSectionCount(int matchingSectionCount)
    {
        _sectionRepository
            .Setup(repository => repository.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Section, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(matchingSectionCount);
    }

    private void SetupLessonLookup(Lesson? lesson)
    {
        _lessonRepository
            .Setup(repository => repository.GetAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Lesson, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lesson);
    }
}
