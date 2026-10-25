using Kursora.Core.Constants;
using Kursora.Core.Settings;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Kursora.Api.Common.Extensions;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddKursoraAuthentication(this IServiceCollection services, IConfiguration configuration, bool registerBearerHandlers = true)
    {
        services.AddOptions<BearerTokenSettings>()
            .Bind(configuration.GetSection(BearerTokenSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RedisSettings>()
            .Bind(configuration.GetSection(RedisSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var bearerTokenSettings = configuration.GetSection(BearerTokenSettings.SectionName).Get<BearerTokenSettings>() ?? new BearerTokenSettings();
        var redisSettings = configuration.GetSection(RedisSettings.SectionName).Get<RedisSettings>() ?? new RedisSettings();

        void ConfigureBearerToken(BearerTokenOptions options)
        {
            options.BearerTokenExpiration = TimeSpan.FromMinutes(bearerTokenSettings.AccessTokenExpirationMinutes);
            options.RefreshTokenExpiration = TimeSpan.FromDays(bearerTokenSettings.RefreshTokenExpirationDays);
        }

        services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, ConfigureBearerToken);

        var dataProtectionBuilder = services.AddDataProtection().SetApplicationName(DataProtectionConstants.ApplicationName);

        if (!string.IsNullOrWhiteSpace(redisSettings.ConnectionString))
        {
            var redisConnection = ConnectionMultiplexer.Connect(redisSettings.ConnectionString);
            services.AddSingleton<IConnectionMultiplexer>(redisConnection);
            dataProtectionBuilder.PersistKeysToStackExchangeRedis(redisConnection, DataProtectionConstants.RedisKey);
        }

        if (registerBearerHandlers)
        {
            services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme, ConfigureBearerToken);

            services.AddAuthorization();
        }

        return services;
    }
}
