using Kursora.Catalog.Domain.Enums;

namespace Kursora.Catalog.Domain.Entities;

public class Course : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public CourseLevel Level { get; set; }
    public CourseStatus Status { get; set; }
    public string? ThumbnailUrl { get; set; }
    public DateTime? PublishedAt { get; set; }

    public Guid InstructorId { get; set; }
    public string InstructorName { get; set; } = string.Empty;

    public decimal AverageRating { get; set; }
    public int RatingCount { get; set; }
    public int EnrollmentCount { get; set; }

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public ICollection<Section> Sections { get; set; } = new List<Section>();
}
