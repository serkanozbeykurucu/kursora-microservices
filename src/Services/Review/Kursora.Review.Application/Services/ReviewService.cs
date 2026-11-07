using AutoMapper;
using AutoMapper.QueryableExtensions;
using FluentValidation;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Dtos.ReviewDtos;
using Kursora.Review.Application.Interfaces.Infrastructure;
using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Application.Interfaces.Services;
using Kursora.Review.Application.Ratings;
using Kursora.Review.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Application.Services;

public class ReviewService : IReviewService
{
    private const string _anonymizedUserName = "Deleted user";

    private readonly IReviewRepository _reviewRepository;
    private readonly IEnrollmentRecordRepository _enrollmentRecordRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly IValidator<CreateReviewRequest> _createReviewValidator;
    private readonly IValidator<UpdateReviewRequest> _updateReviewValidator;
    private readonly IValidator<ReviewSearchRequest> _reviewSearchValidator;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(
        IReviewRepository reviewRepository,
        IEnrollmentRecordRepository enrollmentRecordRepository,
        IEventPublisher eventPublisher,
        IValidator<CreateReviewRequest> createReviewValidator,
        IValidator<UpdateReviewRequest> updateReviewValidator,
        IValidator<ReviewSearchRequest> reviewSearchValidator,
        IMapper mapper,
        UserUtility userUtility,
        ILogger<ReviewService> logger)
    {
        _reviewRepository = reviewRepository;
        _enrollmentRecordRepository = enrollmentRecordRepository;
        _eventPublisher = eventPublisher;
        _createReviewValidator = createReviewValidator;
        _updateReviewValidator = updateReviewValidator;
        _reviewSearchValidator = reviewSearchValidator;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> GetByCourseAsync(ReviewSearchRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = await _reviewSearchValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return new Response(ResponseCode.BadRequest, validationResult.Errors[0].ErrorMessage);
        }

        var reviewsQuery = _reviewRepository.GetQueryable().AsNoTracking().Where(review => review.CourseId == request.CourseId);

        reviewsQuery = ApplySort(reviewsQuery, request.Sort);

        var totalCount = await reviewsQuery.CountAsync(cancellationToken);
        var reviews = await reviewsQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<ReviewDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        var page = new PaginatedResponse<ReviewDto>
        {
            Items = reviews,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return new Response<PaginatedResponse<ReviewDto>>(ResponseCode.Success, page, "Reviews retrieved.");
    }

    public async Task<IServiceResponse> GetSummaryAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        if (courseId == Guid.Empty)
        {
            return new Response(ResponseCode.BadRequest, "Course id is required.");
        }

        var ratingSummary = await _reviewRepository.GetRatingSummaryAsync(courseId, cancellationToken);
        return new Response<RatingSummaryDto>(ResponseCode.Success, ratingSummary, "Rating summary retrieved.");
    }

    public async Task<IServiceResponse> GetMineAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        if (courseId == Guid.Empty)
        {
            return new Response(ResponseCode.BadRequest, "Course id is required.");
        }

        var currentUserId = _userUtility.GetUserId();
        var ownReview = await _reviewRepository.GetAsync(review => review.CourseId == courseId && review.UserId == currentUserId, cancellationToken);

        if (ownReview is null)
        {
            return new Response(ResponseCode.NotFound, "Review not found.");
        }

        return new Response<ReviewDto>(ResponseCode.Success, _mapper.Map<ReviewDto>(ownReview), "Review retrieved.");
    }

    public async Task<IServiceResponse> CreateAsync(CreateReviewRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = await _createReviewValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return new Response(ResponseCode.BadRequest, validationResult.Errors[0].ErrorMessage);
        }

        var currentUserId = _userUtility.GetUserId();
        var isEnrolled = await _enrollmentRecordRepository.CountAsync(record => record.UserId == currentUserId && record.CourseId == request.CourseId, cancellationToken) > 0;

        if (!isEnrolled)
        {
            return new Response(ResponseCode.Forbidden, "You can only review courses you are enrolled in.");
        }

        var existingReviewCount = await _reviewRepository.CountAsync(review => review.CourseId == request.CourseId && review.UserId == currentUserId, cancellationToken);

        if (existingReviewCount > 0)
        {
            return new Response(ResponseCode.Conflict, "You have already reviewed this course.");
        }

        var reviewToCreate = _mapper.Map<ReviewEntity>(request);
        reviewToCreate.UserId = currentUserId;
        reviewToCreate.UserName = _userUtility.GetFullName() ?? _userUtility.GetUserName() ?? "Student";

        var currentSummary = await _reviewRepository.GetRatingSummaryAsync(request.CourseId, cancellationToken);
        var updatedSummary = RatingSummaryCalculator.ApplyCreate(currentSummary, request.Rating);

        await _eventPublisher.PublishAsync(new CourseRatingUpdated(request.CourseId, updatedSummary.Average, updatedSummary.Count), cancellationToken);

        try
        {
            await _reviewRepository.AddAsync(reviewToCreate, cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new Response(ResponseCode.Conflict, "You have already reviewed this course.");
        }

        _logger.LogInformation("Review created. ReviewId: {ReviewId} CourseId: {CourseId} UserId: {UserId}", reviewToCreate.Id, reviewToCreate.CourseId, reviewToCreate.UserId);

        return new Response<ReviewDto>(ResponseCode.Created, _mapper.Map<ReviewDto>(reviewToCreate), "Review created.");
    }

    public async Task<IServiceResponse> UpdateAsync(Guid reviewId, UpdateReviewRequest request, CancellationToken cancellationToken = default)
    {
        var validationResult = await _updateReviewValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return new Response(ResponseCode.BadRequest, validationResult.Errors[0].ErrorMessage);
        }

        var reviewToUpdate = await _reviewRepository.GetAsync(review => review.Id == reviewId, cancellationToken);
        if (reviewToUpdate is null)
        {
            return new Response(ResponseCode.NotFound, "Review not found.");
        }

        if (reviewToUpdate.UserId != _userUtility.GetUserId())
        {
            return new Response(ResponseCode.Forbidden, "You can only update your own review.");
        }

        var previousRating = reviewToUpdate.Rating;
        _mapper.Map(request, reviewToUpdate);

        var currentSummary = await _reviewRepository.GetRatingSummaryAsync(reviewToUpdate.CourseId, cancellationToken);
        var updatedSummary = RatingSummaryCalculator.ApplyUpdate(currentSummary, previousRating, request.Rating);

        await _eventPublisher.PublishAsync(new CourseRatingUpdated(reviewToUpdate.CourseId, updatedSummary.Average, updatedSummary.Count), cancellationToken);

        await _reviewRepository.UpdateAsync(reviewToUpdate, cancellationToken);

        _logger.LogInformation("Review updated. ReviewId: {ReviewId} CourseId: {CourseId}", reviewToUpdate.Id, reviewToUpdate.CourseId);

        return new Response<ReviewDto>(ResponseCode.Success, _mapper.Map<ReviewDto>(reviewToUpdate), "Review updated.");
    }

    public async Task<IServiceResponse> DeleteAsync(Guid reviewId, CancellationToken cancellationToken = default)
    {
        var reviewToDelete = await _reviewRepository.GetAsync(review => review.Id == reviewId, cancellationToken);
        if (reviewToDelete is null)
        {
            return new Response(ResponseCode.NotFound, "Review not found.");
        }

        var isOwner = reviewToDelete.UserId == _userUtility.GetUserId();
        var isAdmin = _userUtility.IsInRole(RoleConstants.Admin);
        if (!isOwner && !isAdmin)
        {
            return new Response(ResponseCode.Forbidden, "You can only delete your own review.");
        }

        var currentSummary = await _reviewRepository.GetRatingSummaryAsync(reviewToDelete.CourseId, cancellationToken);
        var updatedSummary = RatingSummaryCalculator.ApplyDelete(currentSummary, reviewToDelete.Rating);

        await _eventPublisher.PublishAsync(new CourseRatingUpdated(reviewToDelete.CourseId, updatedSummary.Average, updatedSummary.Count), cancellationToken);

        await _reviewRepository.DeleteAsync(reviewToDelete, cancellationToken);

        _logger.LogInformation("Review deleted. ReviewId: {ReviewId} CourseId: {CourseId}", reviewToDelete.Id, reviewToDelete.CourseId);

        return new Response(ResponseCode.NoContent, "Review deleted.");
    }

    public async Task<IServiceResponse> AnonymizeAuthorAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _reviewRepository.AnonymizeAuthorAsync(userId, _anonymizedUserName, cancellationToken);

        _logger.LogInformation("Review authors anonymized. UserId: {UserId}", userId);

        return new Response(ResponseCode.Success, "Review authors anonymized.");
    }

    private static IQueryable<ReviewEntity> ApplySort(IQueryable<ReviewEntity> reviewsQuery, ReviewSort sort)
    {
        return sort switch
        {
            ReviewSort.HighestRating => reviewsQuery
                .OrderByDescending(review => review.Rating)
                .ThenByDescending(review => review.CreatedAt)
                .ThenByDescending(review => review.Id),
            ReviewSort.LowestRating => reviewsQuery
                .OrderBy(review => review.Rating)
                .ThenByDescending(review => review.CreatedAt)
                .ThenByDescending(review => review.Id),
            _ => reviewsQuery
                .OrderByDescending(review => review.CreatedAt)
                .ThenByDescending(review => review.Id)
        };
    }

}

