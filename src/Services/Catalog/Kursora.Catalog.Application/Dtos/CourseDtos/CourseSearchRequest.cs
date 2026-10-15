using Kursora.Catalog.Domain.Enums;
using Kursora.Core.Requests;

namespace Kursora.Catalog.Application.Dtos.CourseDtos;

public class CourseSearchRequest : PaginationRequestDto
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public CourseLevel? Level { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinRating { get; set; }
    public CourseSort Sort { get; set; } = CourseSort.Newest;
}
