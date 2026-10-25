using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Kursora.Api.Common.Extensions;
using Kursora.Api.Common.Middleware;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Gateway.Middleware;
using Kursora.Gateway.Services;
using Serilog;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddKursoraConfiguration();
builder.AddKursoraSerilog();
builder.Services.AddKursoraOpenTelemetry(builder.Configuration);
builder.Services.AddKursoraCors(builder.Configuration);
builder.Services.AddKursoraHealthChecks();
builder.Services.AddKursoraConsulRegistration(builder.Configuration);

var inMemoryConfigProvider = new InMemoryConfigProvider(Array.Empty<RouteConfig>(), Array.Empty<ClusterConfig>());
builder.Services.AddSingleton(inMemoryConfigProvider);
builder.Services.AddSingleton<IProxyConfigProvider>(inMemoryConfigProvider);
builder.Services.AddReverseProxy();
builder.Services.AddHostedService<ConsulDestinationProvider>();

var envelopeJsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
};

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (rejectedContext, cancellationToken) =>
    {
        rejectedContext.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        rejectedContext.HttpContext.Response.ContentType = "application/json";
        await rejectedContext.HttpContext.Response.WriteAsJsonAsync(
            new Response(ResponseCode.TooManyRequests, "Too many requests. Please try again later."),
            envelopeJsonOptions,
            cancellationToken);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var requestPath = httpContext.Request.Path.Value ?? string.Empty;
        var isAuthPath = requestPath.StartsWith("/identity/api/v1/auth", StringComparison.OrdinalIgnoreCase);

        if (isAuthPath)
        {
            return RateLimitPartition.GetFixedWindowLimiter($"auth:{clientIp}", CreateAuthRateLimiterOptions);
        }

        return RateLimitPartition.GetFixedWindowLimiter(clientIp, CreateGlobalRateLimiterOptions);
    });
});

static FixedWindowRateLimiterOptions CreateAuthRateLimiterOptions(string clientPartitionKey)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(clientPartitionKey);
    return new FixedWindowRateLimiterOptions
    {
        PermitLimit = 10,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0
    };
}

static FixedWindowRateLimiterOptions CreateGlobalRateLimiterOptions(string clientPartitionKey)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(clientPartitionKey);
    return new FixedWindowRateLimiterOptions
    {
        PermitLimit = 100,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0
    };
}

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<InstanceIdMiddleware>();
app.UseMiddleware<BlockInternalPathsMiddleware>();
app.UseMiddleware<GatewayResponseEnvelopeMiddleware>();

app.UseCors(PolicyConstants.CorsDefault);
app.UseRateLimiter();
app.UseSerilogRequestLogging();

app.MapKursoraHealthChecks();
app.MapReverseProxy();

await app.RunAsync();
