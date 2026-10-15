using Kursora.Core.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Kursora.Api.Common.Filters;

public class ResponseCodeStatusFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult objectResult && objectResult.Value is IServiceResponse serviceResponse)
        {
            objectResult.StatusCode = (int)serviceResponse.ResponseCode;
        }

        await next();
    }
}
