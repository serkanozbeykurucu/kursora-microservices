using Kursora.Catalog.Domain.Enums;

namespace Kursora.Catalog.Application.Dtos.CourseDtos;

public class CreateCourseRequest
{
    public string Title { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public CourseLevel Level { get; set; }
    public Guid CategoryId { get; set; }
    public string? ThumbnailUrl { get; set; }
}
