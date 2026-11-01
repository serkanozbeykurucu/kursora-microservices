namespace Kursora.Ordering.Application.Dtos.OrderDtos;

public class OrderItemDto
{
    public Guid CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public Guid InstructorId { get; set; }
}
