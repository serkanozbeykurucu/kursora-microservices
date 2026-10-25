using Consul;
using Kursora.Api.Common.Consul;
using Kursora.Core.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Api.Common.Extensions;

public static class ConsulServiceCollectionExtensions
{
    public static IServiceCollection AddKursoraConsulRegistration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ConsulSettings>()
            .Bind(configuration.GetSection(ConsulSettings.SectionName))
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.Address),
                "Consul:Address is required.")
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.Registration.ServiceName),
                "Consul:Registration:ServiceName is required.")
            .ValidateOnStart();

        services.AddSingleton<IConsulClient>(serviceProvider =>
        {
            var consulSettings = configuration.GetSection(ConsulSettings.SectionName).Get<ConsulSettings>() ?? new ConsulSettings();

            return new ConsulClient(consulConfig =>
            {
                consulConfig.Address = new Uri(consulSettings.Address);
            });
        });

        services.AddHostedService<ConsulRegistrationHostedService>();

        return services;
    }
}
