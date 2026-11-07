using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Catalog.Infrastructure.Repositories;

public class CourseRepository : GenericRepository<Course>, ICourseRepository
{
    public CourseRepository(CatalogDbContext context) : base(context)
    {
    }

    public async Task<Course?> GetWithCurriculumAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(course => course.Sections)
            .ThenInclude(section => section.Lessons)
            .AsSplitQuery()
            .FirstOrDefaultAsync(course => course.Id == id, cancellationToken);
    }

    public async Task HardDeleteAsync(Course course, CancellationToken cancellationToken = default)
    {
        _dbSet.Remove(course);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        return await _context.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken);
    }

    public IQueryable<Course> ApplyTextSearch(IQueryable<Course> coursesQuery, string searchTerm)
    {
        var pattern = $"%{searchTerm}%";
        return coursesQuery.Where(course => EF.Functions.ILike(course.Title, pattern) || EF.Functions.ILike(course.ShortDescription, pattern) || EF.Functions.ILike(course.Description, pattern));
    }

    public async Task IncrementEnrollmentCountsAsync(Dictionary<Guid, int> enrollmentIncrementsByCourseId, CancellationToken cancellationToken = default)
    {
        if (enrollmentIncrementsByCourseId.Count == 0)
        {
            return;
        }

        var courseIds = enrollmentIncrementsByCourseId.Keys.ToList();
        var coursesToUpdate = await _dbSet.Where(course => courseIds.Contains(course.Id)).ToListAsync(cancellationToken);

        foreach (var courseToUpdate in coursesToUpdate)
        {
            courseToUpdate.EnrollmentCount += enrollmentIncrementsByCourseId[courseToUpdate.Id];
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ApplyRatingAsync(Guid courseId, decimal averageRating, int ratingCount, CancellationToken cancellationToken = default)
    {
        var courseToUpdate = await _dbSet.FirstOrDefaultAsync(course => course.Id == courseId, cancellationToken);
        if (courseToUpdate is null)
        {
            return;
        }

        courseToUpdate.AverageRating = averageRating;
        courseToUpdate.RatingCount = ratingCount;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
