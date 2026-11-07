using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Domain.Entities;
using Kursora.Review.Infrastructure.Persistence;

namespace Kursora.Review.Infrastructure.Repositories;

public class EnrollmentRecordRepository : GenericRepository<EnrollmentRecord>, IEnrollmentRecordRepository
{
    public EnrollmentRecordRepository(ReviewDbContext context) : base(context)
    {
    }
}
