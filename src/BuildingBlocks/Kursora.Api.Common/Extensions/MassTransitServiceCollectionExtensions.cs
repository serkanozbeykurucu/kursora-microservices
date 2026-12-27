using Kursora.Core.Settings;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Api.Common.Extensions;

public static class MassTransitServiceCollectionExtensions
{
    public static IServiceCollection AddKursoraMassTransit<TDbContext>(this IServiceCollection services, IConfiguration configuration, string serviceName, Action<IBusRegistrationConfigurator>? configureConsumers = null)
       where TDbContext : DbContext
    {
        var rabbitMqSettings = configuration.GetSection(RabbitMqSettings.SectionName).Get<RabbitMqSettings>() ?? new RabbitMqSettings();

        services.AddMassTransit(bus =>
        {
            configureConsumers?.Invoke(bus);

            bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
            {
                outbox.UsePostgres();
                outbox.UseBusOutbox();
            });

            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(prefix: serviceName, includeNamespace: false));

            bus.AddConfigureEndpointsCallback((context, name, cfg) =>
            {
                cfg.UseEntityFrameworkOutbox<TDbContext>(context);
            });

            var useInMemoryTransport = string.Equals(rabbitMqSettings.Host, "in-memory", StringComparison.OrdinalIgnoreCase);
            if (useInMemoryTransport)
            {
                bus.UsingInMemory((context, memory) =>
                {
                    memory.UseMessageRetry(retry => retry.Immediate(3));
                    memory.ConfigureEndpoints(context);
                });
            }
            else
            {
                bus.UsingRabbitMq((context, rabbit) =>
                {
                    rabbit.Host(rabbitMqSettings.Host, rabbitMqSettings.VirtualHost, host =>
                    {
                        host.Username(rabbitMqSettings.Username);
                        host.Password(rabbitMqSettings.Password);
                    });

                    rabbit.UseMessageRetry(retry => retry.Intervals(
                        TimeSpan.Zero,
                        TimeSpan.Zero,
                        TimeSpan.Zero,
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(30),
                        TimeSpan.FromMinutes(2)));

                    rabbit.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}
