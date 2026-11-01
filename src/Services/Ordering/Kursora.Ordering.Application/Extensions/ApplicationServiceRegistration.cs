using FluentValidation;
using Kursora.Ordering.Application.Interfaces.Services;
using Kursora.Ordering.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Ordering.Application.Extensions;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();

        services.AddAutoMapper(typeof(ApplicationServiceRegistration).Assembly);
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceRegistration).Assembly);

        return services;
    }
}
