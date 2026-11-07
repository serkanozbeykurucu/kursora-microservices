using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Application.Services;
using Kursora.Review.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using System.Linq.Expressions;

namespace Kursora.Review.Application.Tests.Services;

public class EnrollmentRecordServiceTests
{
    private readonly Mock<IEnrollmentRecordRepository> _enrollmentRecordRepository = new();
    private readonly Mock<ILogger<EnrollmentRecordService>> _logger = new();
    private readonly EnrollmentRecordService _sut;

    public EnrollmentRecordServiceTests()
    {
        _sut = new EnrollmentRecordService(_enrollmentRecordRepository.Object, _logger.Object);
    }

    [Fact]
    public async Task AddFromOrderAsync_ShouldAddMissingRecords_WhenSomeCoursesAlreadyProjected()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var existingCourseId = Guid.CreateVersion7();
        var newCourseId = Guid.CreateVersion7();
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000100",
            userId,
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>
            {
                new(existingCourseId, "Existing", 49m, Guid.CreateVersion7()),
                new(newCourseId, "New", 79m, Guid.CreateVersion7())
            },
            128m);

        _enrollmentRecordRepository
            .Setup(repository => repository.GetListAsync(It.IsAny<Expression<Func<EnrollmentRecord, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EnrollmentRecord>
            {
                new() { UserId = userId, CourseId = existingCourseId }
            });

        _enrollmentRecordRepository
            .Setup(repository => repository.AddRangeAsync(It.IsAny<List<EnrollmentRecord>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<EnrollmentRecord> records, CancellationToken _) => records);

        // Act
        var serviceResponse = await _sut.AddFromOrderAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _enrollmentRecordRepository.Verify(
            repository => repository.AddRangeAsync(
                It.Is<List<EnrollmentRecord>>(records =>
                    records.Count == 1
                    && records[0].CourseId == newCourseId
                    && records[0].UserId == userId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AddFromOrderAsync_ShouldReturnSuccess_WhenAllRecordsAlreadyExist()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var courseId = Guid.CreateVersion7();
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000101",
            userId,
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>
            {
                new(courseId, "Course", 49m, Guid.CreateVersion7())
            },
            49m);

        _enrollmentRecordRepository
            .Setup(repository => repository.GetListAsync(It.IsAny<Expression<Func<EnrollmentRecord, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EnrollmentRecord>
            {
                new() { UserId = userId, CourseId = courseId }
            });

        // Act
        var serviceResponse = await _sut.AddFromOrderAsync(message, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _enrollmentRecordRepository.Verify(
            repository => repository.AddRangeAsync(It.IsAny<List<EnrollmentRecord>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
