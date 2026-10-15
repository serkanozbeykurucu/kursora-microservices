namespace Kursora.Catalog.Application.Dtos.CourseDtos;

public class LessonDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int Order { get; set; }
    public bool IsPreview { get; set; }
    public string? VideoUrl { get; set; }
}
