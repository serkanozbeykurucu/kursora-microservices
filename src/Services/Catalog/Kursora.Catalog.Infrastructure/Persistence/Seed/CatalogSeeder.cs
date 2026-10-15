using Kursora.Catalog.Domain.Entities;
using Kursora.Catalog.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursora.Catalog.Infrastructure.Persistence.Seed;

public static class CatalogSeeder
{
    private static readonly DateTime _seedTimestamp = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    public static async Task SeedAsync(CatalogDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var hasCategories = await dbContext.Categories.AnyAsync(cancellationToken);
        if (hasCategories)
        {
            logger.LogInformation("Catalog seed skipped; categories already exist.");
            return;
        }

        var categories = CreateCategories();
        var courses = CreateCourses(categories);

        await dbContext.Categories.AddRangeAsync(categories, cancellationToken);
        await dbContext.Courses.AddRangeAsync(courses, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Catalog seed completed. Categories: {CategoryCount}, Courses: {CourseCount}", categories.Count, courses.Count);
    }

    private static List<Category> CreateCategories()
    {
        return [
            CreateCategory(Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa1"), "Programming", "programming"),
            CreateCategory(Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa2"), "Data Science", "data-science"),
            CreateCategory(Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa3"), "DevOps", "devops"),
            CreateCategory(Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa4"), "Design", "design"),
            CreateCategory(Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa5"), "Business", "business"),
            CreateCategory(Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa6"), "Languages", "languages")
            ];
    }

    private static List<Course> CreateCourses(List<Category> categories)
    {
        var programming = categories[0];
        var dataScience = categories[1];
        var devops = categories[2];
        var design = categories[3];
        var business = categories[4];
        var languages = categories[5];

        var courseDefinitions = new (Guid Id, string Title, string Slug, Guid CategoryId, Guid InstructorId, string InstructorName, CourseLevel Level, decimal Price, int SectionCount, int LessonsPerSection)[]
        {
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb01"), "C# Fundamentals", "csharp-fundamentals", programming.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Beginner, 129m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb02"), "ASP.NET Core Web APIs", "aspnet-core-web-apis", programming.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Intermediate, 179m, 4, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb03"), "Entity Framework Core Deep Dive", "ef-core-deep-dive", programming.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Advanced, 199m, 3, 4),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb04"), "Clean Architecture in .NET", "clean-architecture-dotnet", programming.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Advanced, 189m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb05"), "Python for Data Analysis", "python-data-analysis", dataScience.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Beginner, 149m, 3, 4),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb06"), "Machine Learning Essentials", "machine-learning-essentials", dataScience.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Intermediate, 219m, 4, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb07"), "SQL for Analysts", "sql-for-analysts", dataScience.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Beginner, 99m, 2, 4),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb08"), "Docker and Kubernetes", "docker-and-kubernetes", devops.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Intermediate, 169m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb09"), "CI/CD with GitHub Actions", "cicd-github-actions", devops.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Intermediate, 139m, 2, 5),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb10"), "Observability with OpenTelemetry", "observability-opentelemetry", devops.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Advanced, 159m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb11"), "UI Design Foundations", "ui-design-foundations", design.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Beginner, 119m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb12"), "Figma for Product Teams", "figma-for-product-teams", design.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Beginner, 109m, 2, 4),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb13"), "Design Systems at Scale", "design-systems-at-scale", design.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Advanced, 189m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb14"), "Product Strategy Basics", "product-strategy-basics", business.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Beginner, 129m, 2, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb15"), "Startup Finance 101", "startup-finance-101", business.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Beginner, 99m, 2, 4),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb16"), "Agile Delivery Practices", "agile-delivery-practices", business.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Intermediate, 149m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb17"), "English for Developers", "english-for-developers", languages.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Beginner, 79m, 2, 5),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb18"), "Business English Writing", "business-english-writing", languages.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Intermediate, 89m, 3, 3),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb19"), "Spanish Conversation A1", "spanish-conversation-a1", languages.Id, CatalogSeedConstants.AyseInstructorId, CatalogSeedConstants.AyseInstructorName, CourseLevel.Beginner, 69m, 3, 4),
            (Guid.Parse("bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbb20"), "Technical German Essentials", "technical-german-essentials", languages.Id, CatalogSeedConstants.JohnInstructorId, CatalogSeedConstants.JohnInstructorName, CourseLevel.Intermediate, 99m, 2, 4)
        };

        return courseDefinitions
            .Select(definition => CreatePublishedCourse(
                definition.Id,
                definition.Title,
                definition.Slug,
                definition.CategoryId,
                definition.InstructorId,
                definition.InstructorName,
                definition.Level,
                definition.Price,
                definition.SectionCount,
                definition.LessonsPerSection))
            .ToList();
    }

    private static Category CreateCategory(Guid id, string name, string slug)
    {
        return new()
        {
            Id = id,
            Name = name,
            Slug = slug
        };
    }

    private static Course CreatePublishedCourse(Guid id, string title, string slug, Guid categoryId, Guid instructorId, string instructorName, CourseLevel level,
        decimal price,
        int sectionCount,
        int lessonsPerSection)
    {
        var course = new Course
        {
            Id = id,
            Title = title,
            Slug = slug,
            ShortDescription = $"{title} — practical lessons for real projects.",
            Description = $"{title} covers concepts, exercises and a mini project so you can apply what you learn immediately.",
            Price = price,
            Level = level,
            Status = CourseStatus.Published,
            ThumbnailUrl = $"https://cdn.kursora.dev/thumbs/{slug}.jpg",
            PublishedAt = _seedTimestamp,
            InstructorId = instructorId,
            InstructorName = instructorName,
            AverageRating = 4.2m,
            RatingCount = 25,
            EnrollmentCount = 120,
            CategoryId = categoryId
        };

        for (var sectionIndex = 1; sectionIndex <= sectionCount; sectionIndex++)
        {
            var section = new Section
            {
                Id = CreateDeterministicGuid(id, sectionIndex, 0),
                CourseId = id,
                Title = $"Section {sectionIndex}",
                Order = sectionIndex
            };

            for (var lessonIndex = 1; lessonIndex <= lessonsPerSection; lessonIndex++)
            {
                section.Lessons.Add(new Lesson
                {
                    Id = CreateDeterministicGuid(id, sectionIndex, lessonIndex),
                    SectionId = section.Id,
                    Title = $"Lesson {sectionIndex}.{lessonIndex}",
                    DurationMinutes = 8 + lessonIndex,
                    Order = lessonIndex,
                    IsPreview = lessonIndex == 1,
                    VideoUrl = $"https://cdn.kursora.dev/videos/{slug}-s{sectionIndex}-l{lessonIndex}.mp4"
                });
            }

            course.Sections.Add(section);
        }

        return course;
    }

    private static Guid CreateDeterministicGuid(Guid courseId, int sectionIndex, int lessonIndex)
    {
        var bytes = courseId.ToByteArray();
        bytes[14] = (byte)sectionIndex;
        bytes[15] = (byte)lessonIndex;
        return new Guid(bytes);
    }
}
