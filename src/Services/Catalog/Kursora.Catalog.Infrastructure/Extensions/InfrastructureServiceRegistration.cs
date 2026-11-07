using Kursora.Api.Common.Extensions;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Settings;
using Kursora.Catalog.Infrastructure.Caching;
using Kursora.Catalog.Infrastructure.Messaging;
using Kursora.Catalog.Infrastructure.Messaging.Consumers;
using Kursora.Catalog.Infrastructure.Persistence;
using Kursora.Catalog.Infrastructure.Repositories;
using Kursora.Core.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kursora.Catalog.Infrastructure.Extensions;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment hostEnvironment)
    {
        services.AddOptions<CatalogDemoSettings>()
            .Bind(configuration.GetSection(CatalogDemoSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CatalogCacheSettings>()
            .Bind(configuration.GetSection(CatalogCacheSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<CatalogDbContext>(options =>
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

        var redisConnectionString = configuration.GetSection(RedisSettings.SectionName).Get<RedisSettings>()?.ConnectionString;
        if (!string.IsNullOrWhiteSpace(redisConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
            });
        }

        services.AddHybridCache();
        services.AddSingleton<CatalogCacheMetrics>();
        services.AddSingleton<ICacheService, HybridCacheService>();

        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();
        services.AddKursoraMassTransit<CatalogDbContext>(configuration, "catalog", bus =>
        {
            bus.AddConsumer<OrderCompletedConsumer>();
            bus.AddConsumer<CourseRatingUpdatedConsumer>();
        });

        return services;
    }
}
