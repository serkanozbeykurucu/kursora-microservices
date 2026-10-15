namespace Kursora.Catalog.Domain.Entities;

public class Lesson : BaseEntity
{
    public Guid SectionId { get; set; }
    public Section Section { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int Order { get; set; }
    public bool IsPreview { get; set; }
    public string? VideoUrl { get; set; }
}
