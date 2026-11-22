using Kursora.Identity.Api.Controllers;
using Kursora.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Testcontainers.PostgreSql;

namespace Kursora.Identity.Api.Tests;

public class IdentityWebApplicationFactory : WebApplicationFactory<AuthController>, IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;

    public async Task InitializeAsync()
    {
        _postgresContainer = new PostgreSqlBuilder("postgres:17")
            .WithDatabase("identity_db")
            .WithUsername("kursora")
            .WithPassword("change_me")
            .Build();

        await _postgresContainer.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await dbContext.Database.MigrateAsync();

        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityTestSeed");
        await Kursora.Identity.Infrastructure.Persistence.Seed.IdentitySeeder.SeedAsync(scope.ServiceProvider, logger);
    }

    public new async Task DisposeAsync()
    {
        if (_postgresContainer is not null)
        {
            await _postgresContainer.DisposeAsync();
        }

        await base.DisposeAsync();
    }

    protected override void ConfigureWebApplicationBuilder(IHostApplicationBuilder builder)
    {
        if (_postgresContainer is null)
        {
            throw new InvalidOperationException("PostgreSQL container was not started.");
        }

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Database"] = _postgresContainer.GetConnectionString(),
            ["Redis:ConnectionString"] = string.Empty,
            ["Consul:Address"] = "http://localhost:8500",
            ["Consul:Registration:ServiceName"] = "identity-service",
            ["Consul:Registration:Address"] = "localhost",
            ["Consul:Registration:Port"] = "0",
            ["RabbitMq:Host"] = "in-memory",
            ["RabbitMq:VirtualHost"] = "/",
            ["RabbitMq:Username"] = "guest",
            ["RabbitMq:Password"] = "guest"
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            if (_postgresContainer is null)
            {
                throw new InvalidOperationException("PostgreSQL container was not started.");
            }

            services.RemoveAll(typeof(DbContextOptions<IdentityDbContext>));
            services.RemoveAll(typeof(IdentityDbContext));

            var connectionString = _postgresContainer.GetConnectionString();
            services.AddDbContext<IdentityDbContext>(options =>
            {
                options.UseNpgsql(connectionString);
            });
        });
    }
}
