using Kursora.Api.Common.Extensions;
using Kursora.Notification.Application.Interfaces.Infrastructure;
using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Application.Settings;
using Kursora.Notification.Infrastructure.Email;
using Kursora.Notification.Infrastructure.Messaging.Consumers;
using Kursora.Notification.Infrastructure.Persistence;
using Kursora.Notification.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kursora.Notification.Infrastructure.Extensions;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment hostEnvironment)
    {
        services.AddOptions<EmailSettings>()
            .Bind(configuration.GetSection(EmailSettings.SectionName))
            .ValidateOnStart();

        services.AddDbContext<NotificationDbContext>(options =>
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
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IEmailSender, MailKitEmailSender>();

        services.AddKursoraMassTransit<NotificationDbContext>(configuration, "notification", bus =>
        {
            bus.AddConsumer<UserRegisteredConsumer>();
            bus.AddConsumer<OrderCompletedConsumer>();
            bus.AddConsumer<OrderPaymentFailedConsumer>();
            bus.AddConsumer<CoursePublishedConsumer>();
        });

        return services;
    }
}
