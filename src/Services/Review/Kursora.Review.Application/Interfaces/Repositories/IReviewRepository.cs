using Kursora.Review.Application.Dtos.ReviewDtos;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Application.Interfaces.Repositories;

public interface IReviewRepository : IGenericRepository<ReviewEntity>
{
    Task<RatingSummaryDto> GetRatingSummaryAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task AnonymizeAuthorAsync(Guid userId, string anonymizedUserName, CancellationToken cancellationToken = default);
}
