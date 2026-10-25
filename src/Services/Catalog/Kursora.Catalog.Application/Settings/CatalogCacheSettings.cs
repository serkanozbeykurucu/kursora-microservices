namespace Kursora.Catalog.Application.Settings;

public class CatalogCacheSettings
{
    public const string SectionName = "CatalogCache";

    public int CourseDetailTtlSeconds { get; set; } = 600;

    public int CourseSearchTtlSeconds { get; set; } = 60;

    public int CategoriesTtlSeconds { get; set; } = 3600;
}
