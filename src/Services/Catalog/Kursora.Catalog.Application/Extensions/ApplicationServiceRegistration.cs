using FluentValidation;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Catalog.Application.Extensions;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<ICoursePublishingService, CoursePublishingService>();
        services.AddScoped<ICourseLookupService, CourseLookupService>();
        services.AddScoped<ISectionService, SectionService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<ICourseStatisticsService, CourseStatisticsService>();

        services.AddAutoMapper(typeof(ApplicationServiceRegistration).Assembly);
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceRegistration).Assembly);

        return services;
    }
}
