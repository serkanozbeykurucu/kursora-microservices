namespace Kursora.Ordering.Domain.Entities;

public class CartItem : BaseEntity
{
    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;
    public Guid CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public Guid InstructorId { get; set; }
    public string? ThumbnailUrl { get; set; }
}
