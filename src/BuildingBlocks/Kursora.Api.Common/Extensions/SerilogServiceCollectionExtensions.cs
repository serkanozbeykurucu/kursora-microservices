using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Events;

namespace Kursora.Api.Common.Extensions;

public static class SerilogServiceCollectionExtensions
{
    public static WebApplicationBuilder AddKursoraSerilog(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((hostContext, loggerConfiguration) =>
        {
            var serviceName = hostContext.Configuration["Consul:Registration:ServiceName"] ?? "kursora";

            loggerConfiguration
                .ReadFrom.Configuration(hostContext.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Environment", hostContext.HostingEnvironment.EnvironmentName)
                .Enrich.WithProperty("Application", serviceName)
                .Enrich.WithProperty("MachineName", Environment.MachineName)
                .WriteTo.Console();

            var otlpEndpoint = hostContext.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
                ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

            if (!string.IsNullOrWhiteSpace(otlpEndpoint))
            {
                loggerConfiguration.WriteTo.OpenTelemetry(options =>
                {
                    options.Endpoint = otlpEndpoint;
                    options.ResourceAttributes = new Dictionary<string, object>
                    {
                        ["service.name"] = serviceName,
                        ["service.instance.id"] = Environment.MachineName
                    };
                });
            }
        });

        return builder;
    }

    public static WebApplication UseKursoraSerilogRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (httpContext, elapsed, exception) =>
            {
                if (IsHealthCheckPath(httpContext.Request.Path))
                {
                    return LogEventLevel.Verbose;
                }

                if (exception is not null)
                {
                    return LogEventLevel.Error;
                }

                if (httpContext.Response.StatusCode >= 500)
                {
                    return LogEventLevel.Error;
                }

                if (httpContext.Response.StatusCode >= 400)
                {
                    return LogEventLevel.Warning;
                }

                return LogEventLevel.Information;
            };
        });

        return app;
    }

    private static bool IsHealthCheckPath(PathString path)
    {
        return path.StartsWithSegments("/health");
    }
}
