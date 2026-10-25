using Kursora.Api.Common.Extensions;
using Kursora.Api.Common.Middleware;
using Kursora.Core.Constants;
using Kursora.Identity.Api.Extensions;
using Kursora.Identity.Api.Filters;
using Kursora.Identity.Application.Extensions;
using Kursora.Identity.Domain.Entities;
using Kursora.Identity.Infrastructure.Extensions;
using Kursora.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddKursoraConfiguration();
builder.AddKursoraSerilog();
builder.Services.AddKursoraOpenTelemetry(builder.Configuration);
builder.Services.AddKursoraControllers();
builder.Services.AddKursoraApiVersioning();
builder.Services.AddKursoraSwagger();
builder.Services.AddKursoraCors(builder.Configuration);
builder.Services.AddKursoraHealthChecks();
builder.Services.AddKursoraConsulRegistration(builder.Configuration);
builder.Services.AddKursoraUserUtility();

builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment);

builder.Services
    .AddIdentityApiEndpoints<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<IdentityDbContext>();

builder.Services.AddKursoraAuthentication(builder.Configuration, registerBearerHandlers: false);
builder.Services.AddApplicationServices();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<InstanceIdMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(PolicyConstants.CorsDefault);
app.UseAuthentication();
app.UseAuthorization();
app.UseSerilogRequestLogging();
app.MapControllers();

var authGroup = app.MapGroup("api/v1/auth");
authGroup.AddEndpointFilter<DisableIdentityRegisterFilter>();
authGroup.MapIdentityApi<ApplicationUser>();

app.MapKursoraHealthChecks();

if (app.Environment.IsDevelopment())
{
    await app.MigrateAndSeedAsync();
}

await app.RunAsync();

public partial class Program;
