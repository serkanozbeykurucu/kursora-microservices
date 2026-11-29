using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Kursora.Core.Constants;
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
    public async Task CreateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        _createReviewValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<CreateReviewRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new List<ValidationFailure> { new("Rating", "Rating must be between 1 and 5.") }));

        // Act
        var serviceResponse = await _sut.CreateAsync(new CreateReviewRequest(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnBadRequest_WhenValidationFails()
    {
        // Arrange
        _updateReviewValidator
            .Setup(validator => validator.ValidateAsync(It.IsAny<UpdateReviewRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new List<ValidationFailure> { new("Rating", "Rating must be between 1 and 5.") }));

        // Act
        var serviceResponse = await _sut.UpdateAsync(Guid.CreateVersion7(), new UpdateReviewRequest(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnNotFound_WhenReviewMissing()
    {
        // Arrange
        SetupReviewLookup(null);

        // Act
        var serviceResponse = await _sut.UpdateAsync(Guid.CreateVersion7(), new UpdateReviewRequest { Rating = 4 }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReturnForbidden_WhenReviewBelongsToAnotherUser()
    {
        // Arrange
        var reviewOfAnotherUser = CreateReview(Guid.CreateVersion7());
        SetupReviewLookup(reviewOfAnotherUser);

        // Act
        var serviceResponse = await _sut.UpdateAsync(reviewOfAnotherUser.Id, new UpdateReviewRequest { Rating = 4 }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task UpdateAsync_ShouldPublishAndReturnSuccess_WhenOwnerUpdatesReview()
    {
        // Arrange
        var ownReview = CreateReview(_currentUserId, rating: 2);
        SetupReviewLookup(ownReview);
        SetupRatingSummary(ownReview.CourseId, average: 2m, count: 1, ratingBucket: 2);

        // Act
        var serviceResponse = await _sut.UpdateAsync(ownReview.Id, new UpdateReviewRequest { Rating = 5, Comment = "Changed my mind" }, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Success);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(
                It.Is<CourseRatingUpdated>(message => message.CourseId == ownReview.CourseId && message.AverageRating == 5m && message.RatingCount == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNotFound_WhenReviewMissing()
    {
        // Arrange
        SetupReviewLookup(null);

        // Act
        var serviceResponse = await _sut.DeleteAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnForbidden_WhenCallerIsNeitherOwnerNorAdmin()
    {
        // Arrange
        var reviewOfAnotherUser = CreateReview(Guid.CreateVersion7());
        SetupReviewLookup(reviewOfAnotherUser);

        // Act
        var serviceResponse = await _sut.DeleteAsync(reviewOfAnotherUser.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.Forbidden);
    }

    [Fact]
    public async Task DeleteAsync_ShouldPublishAndReturnNoContent_WhenOwnerDeletesReview()
    {
        // Arrange
        var ownReview = CreateReview(_currentUserId, rating: 4);
        SetupReviewLookup(ownReview);
        SetupRatingSummary(ownReview.CourseId, average: 4m, count: 1, ratingBucket: 4);

        // Act
        var serviceResponse = await _sut.DeleteAsync(ownReview.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        _eventPublisher.Verify(
            publisher => publisher.PublishAsync(
                It.Is<CourseRatingUpdated>(message => message.CourseId == ownReview.CourseId && message.RatingCount == 0),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnNoContent_WhenAdminDeletesReviewOfAnotherUser()
    {
        // Arrange
        var reviewOfAnotherUser = CreateReview(Guid.CreateVersion7(), rating: 3);
        SetupReviewLookup(reviewOfAnotherUser);
        SetupRatingSummary(reviewOfAnotherUser.CourseId, average: 3m, count: 1, ratingBucket: 3);
        _userUtility.Setup(utility => utility.IsInRole(RoleConstants.Admin)).Returns(true);

        // Act
        var serviceResponse = await _sut.DeleteAsync(reviewOfAnotherUser.Id, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NoContent);
        _reviewRepository.Verify(
            repository => repository.DeleteAsync(reviewOfAnotherUser, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldReturnBadRequest_WhenCourseIdIsEmpty()
    {
        // Act
        var serviceResponse = await _sut.GetSummaryAsync(Guid.Empty, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldReturnSummary_WhenCourseIdIsValid()
    {
        // Arrange
        var courseId = Guid.CreateVersion7();
        SetupRatingSummary(courseId, average: 4m, count: 1, ratingBucket: 4);

        // Act
        var serviceResponse = await _sut.GetSummaryAsync(courseId, CancellationToken.None);

        // Assert
        var summaryResponse = serviceResponse.Should().BeOfType<Response<RatingSummaryDto>>().Subject;
        summaryResponse.Data!.Count.Should().Be(1);
    }

    [Fact]
    public async Task GetMineAsync_ShouldReturnBadRequest_WhenCourseIdIsEmpty()
    {
        // Act
        var serviceResponse = await _sut.GetMineAsync(Guid.Empty, CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.BadRequest);
    }

    [Fact]
    public async Task GetMineAsync_ShouldReturnNotFound_WhenUserHasNotReviewedCourse()
    {
        // Arrange
        SetupReviewLookup(null);

        // Act
        var serviceResponse = await _sut.GetMineAsync(Guid.CreateVersion7(), CancellationToken.None);

        // Assert
        serviceResponse.ResponseCode.Should().Be(ResponseCode.NotFound);
    }

    [Fact]
    public async Task GetMineAsync_ShouldReturnReview_WhenUserHasReviewedCourse()
    {
        // Arrange
        var ownReview = CreateReview(_currentUserId, rating: 5);
        SetupReviewLookup(ownReview);

        // Act
        var serviceResponse = await _sut.GetMineAsync(ownReview.CourseId, CancellationToken.None);

        // Assert
        var reviewResponse = serviceResponse.Should().BeOfType<Response<ReviewDto>>().Subject;
        reviewResponse.Data!.Rating.Should().Be(5);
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

    private void SetupReviewLookup(ReviewEntity? review)
    {
        _reviewRepository
            .Setup(repository => repository.GetAsync(It.IsAny<Expression<Func<ReviewEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(review);
    }

    private void SetupRatingSummary(Guid courseId, decimal average, int count, int ratingBucket)
    {
        var distribution = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0 };
        distribution[ratingBucket] = count;

        _reviewRepository
            .Setup(repository => repository.GetRatingSummaryAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RatingSummaryDto { Average = average, Count = count, Distribution = distribution });
    }

    private static ReviewEntity CreateReview(Guid ownerId, int rating = 3)
    {
        return new ReviewEntity
        {
            Id = Guid.CreateVersion7(),
            CourseId = Guid.CreateVersion7(),
            UserId = ownerId,
            UserName = "Grace Hopper",
            Rating = rating,
            Comment = "Original comment"
        };
    }
}
