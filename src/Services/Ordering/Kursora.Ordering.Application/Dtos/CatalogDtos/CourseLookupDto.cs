namespace Kursora.Ordering.Application.Dtos.CatalogDtos;

public class CourseLookupDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid InstructorId { get; set; }
    public string? ThumbnailUrl { get; set; }
}
