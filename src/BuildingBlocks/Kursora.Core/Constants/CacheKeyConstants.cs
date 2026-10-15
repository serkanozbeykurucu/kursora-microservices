namespace Kursora.Core.Constants;

public static class CacheKeyConstants
{
    public const string Categories = "categories";
    public const string CategoriesTag = "categories";
    public const string CoursesTag = "courses";

    public static string Course(Guid courseId) => $"course:{courseId}";

    public static string CourseTag(Guid courseId) => $"course:{courseId}";

    public static string Courses(string queryHash) => $"courses:{queryHash}";
}
