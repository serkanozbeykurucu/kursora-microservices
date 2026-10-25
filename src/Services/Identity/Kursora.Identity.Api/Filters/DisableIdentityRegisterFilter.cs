namespace Kursora.Identity.Api.Filters;

public class DisableIdentityRegisterFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var path = context.HttpContext.Request.Path.Value;
        var isRegisterPath = path is not null && path.EndsWith("/register", StringComparison.OrdinalIgnoreCase);

        if (isRegisterPath && HttpMethods.IsPost(context.HttpContext.Request.Method))
        {
            return Results.NotFound();
        }

        return await next(context);
    }
}
