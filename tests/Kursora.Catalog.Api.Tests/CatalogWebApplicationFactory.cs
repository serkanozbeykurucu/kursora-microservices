using System.Net.Http.Headers;
using System.Text.Json;
using Kursora.Catalog.Api.Controllers;
using Kursora.Catalog.Infrastructure.Persistence;
using Kursora.Identity.Api.Controllers;
using Kursora.Identity.Infrastructure.Persistence;
using Kursora.Identity.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace Kursora.Catalog.Api.Tests;

public class CatalogWebApplicationFactory : IAsyncLifetime
{
    private PostgreSqlContainer? _catalogPostgres;
    private PostgreSqlContainer? _identityPostgres;
    private RedisContainer? _redisContainer;
    private CatalogHostFactory? _catalogFactory;
    private IdentityHostFactory? _identityFactory;

    public HttpClient CatalogClient { get; private set; } = null!;

    public HttpClient IdentityClient { get; private set; } = null!;

    public IServiceProvider CatalogServices => _catalogFactory?.Services
        ?? throw new InvalidOperationException("Catalog host was not initialized.");

    public async Task InitializeAsync()
    {
        _catalogPostgres = new PostgreSqlBuilder("postgres:17")
            .WithDatabase("catalog_db")
            .WithUsername("kursora")
            .WithPassword("change_me")
            .Build();

        _identityPostgres = new PostgreSqlBuilder("postgres:17")
            .WithDatabase("identity_db")
            .WithUsername("kursora")
            .WithPassword("change_me")
            .Build();

        _redisContainer = new RedisBuilder("redis:7").Build();

        await Task.WhenAll(
            _catalogPostgres.StartAsync(),
            _identityPostgres.StartAsync(),
            _redisContainer.StartAsync());

        var redisConnectionString = _redisContainer.GetConnectionString();

        _identityFactory = new IdentityHostFactory(_identityPostgres.GetConnectionString(), redisConnectionString);
        _catalogFactory = new CatalogHostFactory(_catalogPostgres.GetConnectionString(), redisConnectionString);

        IdentityClient = _identityFactory.CreateClient();
        CatalogClient = _catalogFactory.CreateClient();

        using (var identityScope = _identityFactory.Services.CreateScope())
        {
            var identityDb = identityScope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await identityDb.Database.MigrateAsync();
            var logger = identityScope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityTestSeed");
            await IdentitySeeder.SeedAsync(identityScope.ServiceProvider, logger);
        }

        using (var catalogScope = _catalogFactory.Services.CreateScope())
        {
            var catalogDb = catalogScope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await catalogDb.Database.MigrateAsync();
        }
    }

    public async Task DisposeAsync()
    {
        CatalogClient.Dispose();
        IdentityClient.Dispose();

        if (_catalogFactory is not null)
        {
            await _catalogFactory.DisposeAsync();
        }

        if (_identityFactory is not null)
        {
            await _identityFactory.DisposeAsync();
        }

        if (_catalogPostgres is not null)
        {
            await _catalogPostgres.DisposeAsync();
        }

        if (_identityPostgres is not null)
        {
            await _identityPostgres.DisposeAsync();
        }

        if (_redisContainer is not null)
        {
            await _redisContainer.DisposeAsync();
        }
    }

    public async Task AuthenticateCatalogAsAsync(string email, string password)
    {
        var loginResponse = await IdentityClient.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        loginResponse.EnsureSuccessStatusCode();

        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var accessToken = loginPayload.GetProperty("accessToken").GetString();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new InvalidOperationException("Identity login did not return an access token.");
        }

        CatalogClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public void ClearCatalogAuthentication()
    {
        CatalogClient.DefaultRequestHeaders.Authorization = null;
    }

    private sealed class CatalogHostFactory : WebApplicationFactory<CoursesController>
    {
        private readonly string _postgresConnectionString;
        private readonly string _redisConnectionString;

        public CatalogHostFactory(string postgresConnectionString, string redisConnectionString)
        {
            _postgresConnectionString = postgresConnectionString;
            _redisConnectionString = redisConnectionString;
        }

        protected override void ConfigureWebApplicationBuilder(IHostApplicationBuilder builder)
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _postgresConnectionString,
                ["Redis:ConnectionString"] = _redisConnectionString,
                ["BearerToken:AccessTokenExpirationMinutes"] = "15",
                ["BearerToken:RefreshTokenExpirationDays"] = "7",
                ["Consul:Address"] = "http://localhost:8500",
                ["Consul:Registration:ServiceName"] = "catalog-service",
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
                services.RemoveAll(typeof(DbContextOptions<CatalogDbContext>));
                services.RemoveAll(typeof(CatalogDbContext));
                services.AddDbContext<CatalogDbContext>(options =>
                {
                    options.UseNpgsql(_postgresConnectionString, npgsql =>
                    {
                        npgsql.MigrationsAssembly(typeof(CatalogDbContext).Assembly.GetName().Name);
                    });
                });
            });
        }
    }

    private sealed class IdentityHostFactory : WebApplicationFactory<AuthController>
    {
        private readonly string _postgresConnectionString;
        private readonly string _redisConnectionString;

        public IdentityHostFactory(string postgresConnectionString, string redisConnectionString)
        {
            _postgresConnectionString = postgresConnectionString;
            _redisConnectionString = redisConnectionString;
        }

        protected override void ConfigureWebApplicationBuilder(IHostApplicationBuilder builder)
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _postgresConnectionString,
                ["Redis:ConnectionString"] = _redisConnectionString,
                ["BearerToken:AccessTokenExpirationMinutes"] = "15",
                ["BearerToken:RefreshTokenExpirationDays"] = "7",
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
                services.RemoveAll(typeof(DbContextOptions<IdentityDbContext>));
                services.RemoveAll(typeof(IdentityDbContext));
                services.AddDbContext<IdentityDbContext>(options =>
                {
                    options.UseNpgsql(_postgresConnectionString, npgsql =>
                    {
                        npgsql.MigrationsAssembly(typeof(IdentityDbContext).Assembly.GetName().Name);
                    });
                });
            });
        }
    }
}
