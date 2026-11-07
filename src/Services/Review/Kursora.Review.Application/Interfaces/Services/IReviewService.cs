using Kursora.Core.Responses;
using Kursora.Review.Application.Dtos.ReviewDtos;

namespace Kursora.Review.Application.Interfaces.Services;

public interface IReviewService
{
    Task<IServiceResponse> GetByCourseAsync(ReviewSearchRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> GetSummaryAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task<IServiceResponse> GetMineAsync(Guid courseId, CancellationToken cancellationToken = default);
    Task<IServiceResponse> CreateAsync(CreateReviewRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> UpdateAsync(Guid reviewId, UpdateReviewRequest request, CancellationToken cancellationToken = default);
    Task<IServiceResponse> DeleteAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task<IServiceResponse> AnonymizeAuthorAsync(Guid userId, CancellationToken cancellationToken = default);
}
