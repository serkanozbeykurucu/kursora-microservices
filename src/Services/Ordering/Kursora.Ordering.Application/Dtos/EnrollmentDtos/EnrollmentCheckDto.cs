namespace Kursora.Ordering.Application.Dtos.EnrollmentDtos;

public class EnrollmentCheckDto
{
    public Guid CourseId { get; set; }
    public bool IsEnrolled { get; set; }
}
