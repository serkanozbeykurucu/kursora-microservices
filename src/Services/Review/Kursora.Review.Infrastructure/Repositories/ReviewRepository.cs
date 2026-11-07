using Kursora.Review.Application.Dtos.ReviewDtos;
using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Application.Ratings;
using Kursora.Review.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Infrastructure.Repositories;

public class ReviewRepository : GenericRepository<ReviewEntity>, IReviewRepository
{
    public ReviewRepository(ReviewDbContext context) : base(context)
    {
    }

    public async Task<RatingSummaryDto> GetRatingSummaryAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        var ratingGroups = await _dbSet
            .AsNoTracking()
            .Where(review => review.CourseId == courseId)
            .GroupBy(review => review.Rating)
            .Select(group => new { Rating = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var distribution = ratingGroups.ToDictionary(group => group.Rating, group => group.Count);
        return RatingSummaryCalculator.FromDistribution(distribution);
    }

    public async Task AnonymizeAuthorAsync(Guid userId, string anonymizedUserName, CancellationToken cancellationToken = default)
    {
        var reviewsToAnonymize = await _dbSet
            .Where(review => review.UserId == userId && review.UserName != anonymizedUserName)
            .ToListAsync(cancellationToken);

        if (reviewsToAnonymize.Count == 0)
        {
            return;
        }

        foreach (var reviewToAnonymize in reviewsToAnonymize)
        {
            reviewToAnonymize.UserName = anonymizedUserName;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
