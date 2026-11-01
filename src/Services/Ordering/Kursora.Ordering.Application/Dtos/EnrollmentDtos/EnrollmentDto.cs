namespace Kursora.Ordering.Application.Dtos.EnrollmentDtos;

public class EnrollmentDto
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid OrderId { get; set; }
    public DateTime CreatedAt { get; set; }
}
