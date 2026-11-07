using Kursora.Catalog.Domain.Entities;

namespace Kursora.Catalog.Application.Interfaces.Repositories;

public interface ICourseRepository : IGenericRepository<Course>
{
    Task<Course?> GetWithCurriculumAsync(Guid id, CancellationToken cancellationToken = default);
    Task HardDeleteAsync(Course course, CancellationToken cancellationToken = default);
    Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken = default);
    IQueryable<Course> ApplyTextSearch(IQueryable<Course> coursesQuery, string searchTerm);
    Task IncrementEnrollmentCountsAsync(Dictionary<Guid, int> enrollmentIncrementsByCourseId, CancellationToken cancellationToken = default);
    Task ApplyRatingAsync(Guid courseId, decimal averageRating, int ratingCount, CancellationToken cancellationToken = default);
}
