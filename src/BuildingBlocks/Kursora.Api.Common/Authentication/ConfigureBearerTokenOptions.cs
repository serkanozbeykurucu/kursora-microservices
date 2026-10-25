using Kursora.Core.Settings;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Kursora.Api.Common.Authentication;

public class ConfigureBearerTokenOptions : IConfigureNamedOptions<BearerTokenOptions>
{
    private readonly IOptionsMonitor<BearerTokenSettings> _bearerTokenSettings;

    public ConfigureBearerTokenOptions(IOptionsMonitor<BearerTokenSettings> bearerTokenSettings)
    {
        _bearerTokenSettings = bearerTokenSettings;
    }

    public void Configure(BearerTokenOptions options)
    {
        Configure(Options.DefaultName, options);
    }

    public void Configure(string? name, BearerTokenOptions options)
    {
        if (name != IdentityConstants.BearerScheme && name != Options.DefaultName)
        {
            return;
        }

        var settings = _bearerTokenSettings.CurrentValue;
        options.BearerTokenExpiration = TimeSpan.FromMinutes(settings.AccessTokenExpirationMinutes);
        options.RefreshTokenExpiration = TimeSpan.FromDays(settings.RefreshTokenExpirationDays);
    }
}
