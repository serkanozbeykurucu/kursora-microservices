using Microsoft.AspNetCore.Builder;
using Serilog;

namespace Kursora.Api.Common.Extensions;

public static class SerilogServiceCollectionExtensions
{
    public static WebApplicationBuilder AddKursoraSerilog(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((hostContext, loggerConfiguration) =>
        {
            loggerConfiguration
                .ReadFrom.Configuration(hostContext.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Environment", hostContext.HostingEnvironment.EnvironmentName)
                .Enrich.WithProperty("Application", hostContext.Configuration["Consul:Registration:ServiceName"] ?? "kursora")
                .Enrich.WithProperty("MachineName", Environment.MachineName)
                .WriteTo.Console();

            var otlpEndpoint = hostContext.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
                ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

            if (!string.IsNullOrWhiteSpace(otlpEndpoint))
            {
                loggerConfiguration.WriteTo.OpenTelemetry(options =>
                {
                    options.Endpoint = otlpEndpoint;
                });
            }
        });

        return builder;
    }
}
