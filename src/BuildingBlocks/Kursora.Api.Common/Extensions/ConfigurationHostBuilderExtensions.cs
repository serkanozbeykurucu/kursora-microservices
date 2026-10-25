using Kursora.Api.Common.Configuration;
using Kursora.Core.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace Kursora.Api.Common.Extensions;

public static class ConfigurationHostBuilderExtensions
{
    public static WebApplicationBuilder AddKursoraConfiguration(this WebApplicationBuilder builder)
    {
        var consulAddress = builder.Configuration[$"{ConsulSettings.SectionName}:Address"];
        var serviceName = builder.Configuration[$"{ConsulSettings.SectionName}:Registration:ServiceName"];

        if (string.IsNullOrWhiteSpace(consulAddress) || string.IsNullOrWhiteSpace(serviceName))
        {
            return builder;
        }

        builder.Configuration.Sources.Add(new ConsulKeyValueConfigurationSource
        {
            ConsulAddress = consulAddress,
            Key = "kursora/shared",
            Optional = true
        });

        builder.Configuration.Sources.Add(new ConsulKeyValueConfigurationSource
        {
            ConsulAddress = consulAddress,
            Key = $"kursora/{serviceName}",
            Optional = true
        });

        builder.Configuration.AddEnvironmentVariables();

        return builder;
    }
}
