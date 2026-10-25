using System.Text.Json;
using System.Text.Json.Serialization;
using Kursora.Core.Responses;

namespace Kursora.Gateway.Middleware;

public class BlockInternalPathsMiddleware
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly RequestDelegate _next;

    public BlockInternalPathsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.Value is not null && context.Request.Path.Value.Contains("/internal/", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new Response(ResponseCode.NotFound, "The requested resource was not found."), _jsonOptions);
            return;
        }

        await _next(context);
    }
}
