using Kursora.Ordering.Application.Interfaces.Repositories;
using Kursora.Ordering.Domain.Entities;
using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Ordering.Infrastructure.Repositories;

public class EnrollmentRepository : GenericRepository<Enrollment>, IEnrollmentRepository
{
    public EnrollmentRepository(OrderingDbContext context) : base(context)
    {
    }

    public async Task<List<Guid>> GetEnrolledCourseIdsAsync(Guid userId, List<Guid> courseIds, CancellationToken cancellationToken = default)
    {
        if (courseIds.Count == 0)
        {
            return new List<Guid>();
        }

        return await _dbSet.AsNoTracking()
            .Where(enrollment => enrollment.UserId == userId && courseIds.Contains(enrollment.CourseId))
            .Select(enrollment => enrollment.CourseId)
            .ToListAsync(cancellationToken);
    }
}
