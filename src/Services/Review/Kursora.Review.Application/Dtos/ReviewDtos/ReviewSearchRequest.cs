using Kursora.Core.Requests;
using Kursora.Review.Domain.Enums;

namespace Kursora.Review.Application.Dtos.ReviewDtos;

public class ReviewSearchRequest : PaginationRequestDto
{
    public Guid CourseId { get; set; }
    public ReviewSort Sort { get; set; } = ReviewSort.Newest;
}
