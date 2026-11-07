using FluentValidation;
using Kursora.Review.Application.Interfaces.Services;
using Kursora.Review.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Review.Application.Extensions;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IEnrollmentRecordService, EnrollmentRecordService>();

        services.AddAutoMapper(typeof(ApplicationServiceRegistration).Assembly);
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceRegistration).Assembly);

        return services;
    }
}
