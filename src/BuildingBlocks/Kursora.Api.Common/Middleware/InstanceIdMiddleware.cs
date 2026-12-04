using Microsoft.AspNetCore.Http;

namespace Kursora.Api.Common.Middleware;

public class InstanceIdMiddleware
{
    public const string HeaderName = "X-Instance-Id";

    private readonly RequestDelegate _next;

    public InstanceIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(HeaderName))
            {
                context.Response.Headers[HeaderName] = Environment.MachineName;
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
