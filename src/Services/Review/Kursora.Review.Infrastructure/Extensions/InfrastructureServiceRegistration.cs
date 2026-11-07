using Kursora.Api.Common.Extensions;
using Kursora.Review.Application.Interfaces.Infrastructure;
using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Infrastructure.Messaging;
using Kursora.Review.Infrastructure.Messaging.Consumers;
using Kursora.Review.Infrastructure.Persistence;
using Kursora.Review.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kursora.Review.Infrastructure.Extensions;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment hostEnvironment)
    {
        services.AddDbContext<ReviewDbContext>(options =>
        {
            options.UseNpgsql(configuration.GetConnectionString("Database"), npgsql =>
            {
                npgsql.EnableRetryOnFailure(3, TimeSpan.FromSeconds(10), null);
                npgsql.CommandTimeout(30);
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory");
                npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });

            options.ConfigureWarnings(warnings =>
            {
                warnings.Throw(CoreEventId.RowLimitingOperationWithoutOrderByWarning);
                warnings.Throw(RelationalEventId.MultipleCollectionIncludeWarning);
            });

            if (hostEnvironment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IEnrollmentRecordRepository, EnrollmentRecordRepository>();
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        services.AddKursoraMassTransit<ReviewDbContext>(configuration, "review", bus =>
        {
            bus.AddConsumer<OrderCompletedConsumer>();
            bus.AddConsumer<UserDeletedConsumer>();
        });

        return services;
    }
}
