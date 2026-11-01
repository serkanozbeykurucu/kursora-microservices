using Kursora.Ordering.Domain.Entities;

namespace Kursora.Ordering.Application.Interfaces.Repositories;

public interface IEnrollmentRepository : IGenericRepository<Enrollment>
{
    Task<List<Guid>> GetEnrolledCourseIdsAsync(Guid userId, List<Guid> courseIds, CancellationToken cancellationToken = default);
}
