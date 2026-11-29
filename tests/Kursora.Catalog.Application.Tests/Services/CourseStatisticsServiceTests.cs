using FluentAssertions;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Services;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Catalog.Application.Tests.Services;

public class CourseStatisticsServiceTests
{
    private readonly Mock<ICourseRepository> _courseRepository = new();
    private readonly Mock<ICacheService> _cacheService = new();
    private readonly Mock<ILogger<CourseStatisticsService>> _logger = new();
    private readonly CourseStatisticsService _sut;

    public CourseStatisticsServiceTests()
    {
        _courseRepository
            .Setup(repository => repository.IncrementEnrollmentCountsAsync(It.IsAny<Dictionary<Guid, int>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _courseRepository
            .Setup(repository => repository.ApplyRatingAsync(It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _cacheService
            .Setup(cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _sut = new CourseStatisticsService(
            _courseRepository.Object,
            _cacheService.Object,
            _logger.Object);
    }

    [Fact]
    public async Task IncrementEnrollmentsAsync_ShouldBatchIncrementAndInvalidateCache()
    {
        // Arrange
        var firstCourseId = Guid.CreateVersion7();
        var secondCourseId = Guid.CreateVersion7();
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000010",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>
            {
                new(firstCourseId, "Course A", 49m, Guid.CreateVersion7()),
                new(secondCourseId, "Course B", 79m, Guid.CreateVersion7())
            },
            128m);

        // Act
        var serviceResponse = await _sut.IncrementEnrollmentsAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _courseRepository.Verify(
            repository => repository.IncrementEnrollmentCountsAsync(
                It.Is<Dictionary<Guid, int>>(increments =>
                    increments.Count == 2
                    && increments[firstCourseId] == 1
                    && increments[secondCourseId] == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _cacheService.Verify(
            cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task IncrementEnrollmentsAsync_ShouldReturnSuccessWithoutWriting_WhenOrderHasNoItems()
    {
        // Arrange
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000011",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>(),
            0m);

        // Act
        var serviceResponse = await _sut.IncrementEnrollmentsAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _courseRepository.Verify(
            repository => repository.IncrementEnrollmentCountsAsync(It.IsAny<Dictionary<Guid, int>>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _cacheService.Verify(
            cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ApplyRatingAsync_ShouldPersistRatingAndInvalidateCache()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        var message = new CourseRatingUpdated(courseId, 4.5m, 2);

        // Act
        var serviceResponse = await _sut.ApplyRatingAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _courseRepository.Verify(
            repository => repository.ApplyRatingAsync(courseId, 4.5m, 2, It.IsAny<CancellationToken>()),
            Times.Once);
        _cacheService.Verify(
            cache => cache.RemoveByTagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }
}
