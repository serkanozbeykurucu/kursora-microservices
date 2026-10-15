using System.Text.Json;
using System.Text.Json.Serialization;
using Kursora.Api.Common.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Api.Common.Extensions;

public static class ControllerServiceCollectionExtensions
{
    public static IServiceCollection AddKursoraControllers(this IServiceCollection services)
    {
        services.AddControllers(options =>
            {
                options.Filters.Add<ResponseCodeStatusFilter>();
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            })
            .ConfigureApiBehaviorOptions(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });

        return services;
    }
}
