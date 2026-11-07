namespace Kursora.Review.Domain.Entities;

public class Review : BaseEntity
{
    public Guid CourseId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
}
