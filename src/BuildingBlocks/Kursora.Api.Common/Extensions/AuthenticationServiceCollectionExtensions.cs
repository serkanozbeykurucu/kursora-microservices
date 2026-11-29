using Kursora.Api.Common.Authentication;
using Kursora.Core.Constants;
using Kursora.Core.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Kursora.Api.Common.Extensions;

public static class AuthenticationServiceCollectionExtensions
{
    private const string TestingEnvironmentName = "Testing";
    private const string TestOrBearerScheme = "TestOrBearer";

    public static IServiceCollection AddKursoraAuthentication(this IServiceCollection services, IConfiguration configuration, bool registerBearerHandlers = true, IHostEnvironment? environment = null)
    {
        services.AddOptions<BearerTokenSettings>()
            .Bind(configuration.GetSection(BearerTokenSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RedisSettings>()
            .Bind(configuration.GetSection(RedisSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IConfigureNamedOptions<BearerTokenOptions>, ConfigureBearerTokenOptions>();
        services.AddSingleton<IOptionsChangeTokenSource<BearerTokenOptions>>(serviceProvider =>
            new ConfigurationChangeTokenSource<BearerTokenOptions>(
                IdentityConstants.BearerScheme,
                serviceProvider.GetRequiredService<IConfiguration>()));

        var redisSettings = configuration.GetSection(RedisSettings.SectionName).Get<RedisSettings>() ?? new RedisSettings();

        var dataProtectionBuilder = services.AddDataProtection().SetApplicationName(DataProtectionConstants.ApplicationName);

        if (!string.IsNullOrWhiteSpace(redisSettings.ConnectionString))
        {
            var redisConnection = ConnectionMultiplexer.Connect(redisSettings.ConnectionString);
            services.AddSingleton<IConnectionMultiplexer>(redisConnection);
            dataProtectionBuilder.PersistKeysToStackExchangeRedis(redisConnection, DataProtectionConstants.RedisKey);
        }

        if (!registerBearerHandlers)
        {
            return services;
        }

        var authenticationBuilder = services.AddAuthentication(IdentityConstants.BearerScheme);
        authenticationBuilder.AddBearerToken(IdentityConstants.BearerScheme);
        services.AddAuthorization();

        var isTestingEnvironment = environment?.IsEnvironment(TestingEnvironmentName) == true;
        if (isTestingEnvironment)
        {
            AddTestAuthenticationScheme(services, authenticationBuilder);
        }

        return services;
    }

    private static void AddTestAuthenticationScheme(IServiceCollection services, AuthenticationBuilder authenticationBuilder)
    {
        authenticationBuilder.AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, null);
        authenticationBuilder.AddPolicyScheme(TestOrBearerScheme, TestOrBearerScheme, options =>
        {
            options.ForwardDefaultSelector = httpContext =>
            {
                var authorizationHeader = httpContext.Request.Headers.Authorization.ToString();
                var isTestHeader = authorizationHeader.StartsWith(TestAuthenticationHandler.HeaderPrefix, StringComparison.OrdinalIgnoreCase);

                return isTestHeader ? TestAuthenticationHandler.SchemeName : IdentityConstants.BearerScheme;
            };
        });

        services.Configure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = TestOrBearerScheme;
        });
    }
}
