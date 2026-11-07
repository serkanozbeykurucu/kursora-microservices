namespace Kursora.Review.Domain.Entities;

public class EnrollmentRecord : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
}
