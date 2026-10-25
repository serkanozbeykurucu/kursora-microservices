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
}
