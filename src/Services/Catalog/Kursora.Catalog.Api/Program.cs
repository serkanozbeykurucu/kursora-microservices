using Kursora.Api.Common.Extensions;
using Kursora.Api.Common.Middleware;
using Kursora.Catalog.Api.Extensions;
using Kursora.Catalog.Application.Extensions;
using Kursora.Catalog.Infrastructure.Extensions;
using Kursora.Core.Constants;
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
    await app.MigrateAndSeedAsync();
}

await app.RunAsync();

public partial class Program;
