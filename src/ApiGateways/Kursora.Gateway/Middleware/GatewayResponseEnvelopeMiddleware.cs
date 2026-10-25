using System.Text.Json;
using System.Text.Json.Serialization;
using Kursora.Core.Responses;

namespace Kursora.Gateway.Middleware;

public class GatewayResponseEnvelopeMiddleware
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly RequestDelegate _next;

    public GatewayResponseEnvelopeMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        if (context.Response.HasStarted)
        {
            return;
        }

        if (context.Response.StatusCode == StatusCodes.Status502BadGateway || context.Response.StatusCode == StatusCodes.Status503ServiceUnavailable)
        {
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new Response(ResponseCode.ServiceUnavailable, "The upstream service is unavailable."), _jsonOptions);
        }
    }
}
