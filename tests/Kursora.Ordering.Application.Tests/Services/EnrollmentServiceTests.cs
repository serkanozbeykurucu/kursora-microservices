using AutoMapper;
using FluentAssertions;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Ordering.Application.Dtos.EnrollmentDtos;
using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Application.Mappings;
using Kursora.Ordering.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Kursora.Ordering.Application.Tests.Services;

public class EnrollmentServiceTests
{
    private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
    private readonly Mock<ILogger<EnrollmentService>> _logger = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly EnrollmentService _sut;
    private readonly Guid _userId = Guid.CreateVersion7();

    public EnrollmentServiceTests()
    {
        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<OrderProfile>()).CreateMapper();
        _userUtility.Setup(utility => utility.GetUserId()).Returns(_userId);
        _sut = new EnrollmentService(_enrollmentRepository.Object, mapper, _userUtility.Object, _logger.Object);
    }

    [Fact]
    public async Task CheckAsync_ShouldReturnIsEnrolledTrue_WhenUserOwnsCourse()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        _enrollmentRepository
            .Setup(repository => repository.GetEnrolledCourseIdsAsync(_userId, It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { courseId });

        // Act
        var serviceResponse = await _sut.CheckAsync(courseId, CancellationToken.None);

        // Assert
        var checkResponse = serviceResponse.Should().BeOfType<Response<EnrollmentCheckDto>>().Subject;
        checkResponse.Data!.IsEnrolled.Should().BeTrue();
    }

    [Fact]
    public async Task CheckAsync_ShouldReturnIsEnrolledFalse_WhenUserDoesNotOwnCourse()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        _enrollmentRepository
            .Setup(repository => repository.GetEnrolledCourseIdsAsync(_userId, It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        // Act
        var serviceResponse = await _sut.CheckAsync(courseId, CancellationToken.None);

        // Assert
        var checkResponse = serviceResponse.Should().BeOfType<Response<EnrollmentCheckDto>>().Subject;
        checkResponse.Data!.IsEnrolled.Should().BeFalse();
    }
}
