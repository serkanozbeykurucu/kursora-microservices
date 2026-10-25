using Kursora.Core.Constants;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Api.Common.Extensions;

public static class CorsServiceCollectionExtensions
{
    public const string CorsOriginsSectionName = "Cors:AllowedOrigins";

    public static IServiceCollection AddKursoraCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection(CorsOriginsSectionName).Get<string[]>() ?? ["http://localhost:3000"];

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyConstants.CorsDefault, policy =>
            {
                policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
            });
        });

        return services;
    }
}
