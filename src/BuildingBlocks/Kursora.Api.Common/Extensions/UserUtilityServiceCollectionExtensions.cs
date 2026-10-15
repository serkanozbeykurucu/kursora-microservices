using Kursora.Core.Utilities;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Api.Common.Extensions;

public static class UserUtilityServiceCollectionExtensions
{
    public static IServiceCollection AddKursoraUserUtility(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<UserUtility>();
        return services;
    }
}
