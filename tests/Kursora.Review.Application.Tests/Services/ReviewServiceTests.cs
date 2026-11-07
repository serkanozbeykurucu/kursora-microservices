using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Dtos.ReviewDtos;
using Kursora.Review.Application.Interfaces.Infrastructure;
using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Application.Mappings;
using Kursora.Review.Application.Services;
using Kursora.Review.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Linq.Expressions;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Application.Tests.Services;

public class ReviewServiceTests
{
    private readonly Mock<IReviewRepository> _reviewRepository = new();
    private readonly Mock<IEnrollmentRecordRepository> _enrollmentRecordRepository = new();
    private readonly Mock<IEventPublisher> _eventPublisher = new();
    private readonly Mock<IValidator<CreateReviewRequest>> _createReviewValidator = new();
    private readonly Mock<IValidator<UpdateReviewRequest>> _updateReviewValidator = new();
    private readonly Mock<IValidator<ReviewSearchRequest>> _reviewSearchValidator = new();
    private readonly Mock<UserUtility> _userUtility = new(Mock.Of<IHttpContextAccessor>());
    private readonly Mock<ILogger<ReviewService>> _logger = new();
    private readonly Guid _currentUserId = Guid.CreateVersion7();
    private readonly ReviewService _sut;

    public ReviewServiceTests()
    {
        _createReviewValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<CreateReviewRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _updateReviewValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<UpdateReviewRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _reviewSearchValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<ReviewSearchRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _eventPublisher
            .Setup(publisher => publisher.PublishAsync(It.IsAny<CourseRatingUpdated>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _userUtility.Setup(utility => utility.GetUserId()).Returns(_currentUserId);
        _userUtility.Setup(utility => utility.GetFullName()).Returns("Ada Lovelace");
        _userUtility.Setup(utility => utility.GetUserName()).Returns("Ada Lovelace");
        _userUtility.Setup(utility => utility.IsInRole(It.IsAny<string>())).Returns(false);

        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<ReviewProfile>()).CreateMapper();

        _sut = new ReviewService(
            _reviewRepository.Object,
            _enrollmentRecordRepository.Object,
            _eventPublisher.Object,
            _createReviewValidator.Object,
            _updateReviewValidator.Object,
            _reviewSearchValidator.Object,
            mapper,
            _userUtility.Object,
            _logger.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnForbidden_WhenUserIsNotEnrolled()
    {
        // Arrange
        var request = new CreateReviewRequest
        {
            CourseId = Guid.CreateVersion7(),
            Rating = 5,
            Comment = "Great course"
        };

        _enrollmentRecordRepository
            .Setup(repository => repository.CountAsync(It.IsAny<Expression<Func<EnrollmentRecord, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(It.IsAny<CourseRatingUpdated>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldReturnConflict_WhenReviewAlreadyExists()
    {
        // Arrange
        var request = new CreateReviewRequest
        {
            CourseId = Guid.CreateVersion7(),
            Rating = 4,
            Comment = "Solid"
        };

        _enrollmentRecordRepository
            .Setup(repository => repository.CountAsync(It.IsAny<Expression<Func<EnrollmentRecord, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _reviewRepository
            .Setup(repository => repository.CountAsync(It.IsAny<Expression<Func<ReviewEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Conflict);
    }

    [Fact]
    public async Task CreateAsync_ShouldPublishCourseRatingUpdatedAndSave_WhenRequestIsValid()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        var request = new CreateReviewRequest
        {
            CourseId = courseId,
            Rating = 5,
            Comment = "Excellent"
        };

        _enrollmentRecordRepository
            .Setup(repository => repository.CountAsync(It.IsAny<Expression<Func<EnrollmentRecord, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _reviewRepository
            .Setup(repository => repository.CountAsync(It.IsAny<Expression<Func<ReviewEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        _reviewRepository
            .Setup(repository => repository.GetRatingSummaryAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RatingSummaryDto
            {
                Average = 4m,
                Count = 1,
                Distribution = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 1, [5] = 0 }
            });

        _reviewRepository
            .Setup(repository => repository.AddAsync(It.IsAny<ReviewEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReviewEntity review, CancellationToken _) =>
            {
                review.Id = Guid.CreateVersion7();
                return review;
            });

        // Act
        var serviceResponse = await _sut.CreateAsync(request, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Created);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(
                It.Is<CourseRatingUpdated>(message =>
                    message.CourseId == courseId
                    && message.RatingCount == 2
                    && message.AverageRating == 4.5m),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _reviewRepository.Verify(
            repository => repository.AddAsync(It.IsAny<ReviewEntity>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AnonymizeAuthorAsync_ShouldCallRepository()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        _reviewRepository
            .Setup(repository => repository.AnonymizeAuthorAsync(userId, "Deleted user", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var serviceResponse = await _sut.AnonymizeAuthorAsync(userId, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _reviewRepository.Verify(
            repository => repository.AnonymizeAuthorAsync(userId, "Deleted user", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
