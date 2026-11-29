using Kursora.Notification.Api.Controllers;
using Kursora.Notification.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace Kursora.Notification.Api.Tests;

public class NotificationWebApplicationFactory : WebApplicationFactory<NotificationsController>, IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;

    public async Task InitializeAsync()
    {
        _postgresContainer = new PostgreSqlBuilder("postgres:17")
            .WithDatabase("notification_db")
            .WithUsername("kursora")
            .WithPassword("change_me")
            .Build();

        await _postgresContainer.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
        await dbContext.Database.MigrateAsync();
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
            ["BearerToken:AccessTokenExpirationMinutes"] = "15",
            ["BearerToken:RefreshTokenExpirationDays"] = "7",
            ["Consul:Address"] = "http://localhost:8500",
            ["Consul:Registration:ServiceName"] = "notification-service",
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

            services.RemoveAll(typeof(DbContextOptions<NotificationDbContext>));
            services.RemoveAll(typeof(NotificationDbContext));

            var connectionString = _postgresContainer.GetConnectionString();
            services.AddDbContext<NotificationDbContext>(options =>
            {
                options.UseNpgsql(connectionString);
            });
        });
    }
}
