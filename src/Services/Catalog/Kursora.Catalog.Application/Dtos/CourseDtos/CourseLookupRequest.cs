namespace Kursora.Catalog.Application.Dtos.CourseDtos;

public class CourseLookupRequest
{
    public List<Guid> CourseIds { get; set; } = new();
}
