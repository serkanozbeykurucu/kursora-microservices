namespace Kursora.Ordering.Application.Dtos.CartDtos;

public class CartItemDto
{
    public Guid CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public Guid InstructorId { get; set; }
    public string? ThumbnailUrl { get; set; }
}
