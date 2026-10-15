using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Kursora.Api.Common.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException validationException)
        {
            _logger.LogWarning(validationException, "Validation failed on {Path}", context.Request.Path);
            await WriteAsync(context, 400, new Response(ResponseCode.BadRequest, string.Join("; ", validationException.Errors)));
        }
        catch (BaseException baseException)
        {
            _logger.LogWarning(baseException, "Handled exception on {Path}", context.Request.Path);
            ResponseCode responseCode;
            if (Enum.IsDefined(typeof(ResponseCode), baseException.StatusCode))
            {
                responseCode = (ResponseCode)baseException.StatusCode;
            }
            else
            {
                responseCode = ResponseCode.Fail;
            }

            await WriteAsync(context, baseException.StatusCode, new Response(responseCode, baseException.Message));
        }
        catch (Exception unexpectedException)
        {
            _logger.LogError(unexpectedException, "Unhandled exception on {Path}", context.Request.Path);
            await WriteAsync(context, 500, new Response(ResponseCode.Fail, "An unexpected error occurred."));
        }
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, IServiceResponse body)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(body, body.GetType());
    }
}
