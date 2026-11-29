using Kursora.Api.Common.Extensions;
using Kursora.Api.Common.Middleware;
using Kursora.Core.Constants;
using Kursora.Notification.Api.Extensions;
using Kursora.Notification.Application.Extensions;
using Kursora.Notification.Infrastructure.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddKursoraConfiguration();
builder.AddKursoraSerilog();
builder.Services.AddKursoraOpenTelemetry(builder.Configuration);
builder.Services.AddKursoraControllers();
builder.Services.AddKursoraApiVersioning();
builder.Services.AddKursoraSwagger();
builder.Services.AddKursoraAuthentication(builder.Configuration, environment: builder.Environment);
builder.Services.AddKursoraCors(builder.Configuration);
builder.Services.AddKursoraHealthChecks();
builder.Services.AddKursoraConsulRegistration(builder.Configuration);
builder.Services.AddKursoraUserUtility();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment);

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
app.MapKursoraHealthChecks();

if (app.Environment.IsDevelopment())
{
    await app.MigrateAsync();
}

await app.RunAsync();

public partial class Program;
