using Microsoft.AspNetCore.Authentication;

namespace Kursora.Catalog.Api.Authentication;

public static class DevelopmentAuthenticationExtensions
{
    public static IServiceCollection AddDevelopmentAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(DevelopmentAuthenticationDefaults.AuthenticationScheme)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                DevelopmentAuthenticationDefaults.AuthenticationScheme,
                options => { });

        services.AddAuthorization();

        return services;
    }
}
