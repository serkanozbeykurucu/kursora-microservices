namespace Kursora.Ordering.Domain.Entities;

public class Enrollment : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
}
