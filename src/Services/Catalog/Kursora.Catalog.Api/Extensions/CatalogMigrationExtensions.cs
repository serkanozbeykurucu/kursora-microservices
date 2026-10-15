using Kursora.Catalog.Infrastructure.Persistence;
using Kursora.Catalog.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Catalog.Api.Extensions;

public static class CatalogMigrationExtensions
{
    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("CatalogMigration");

        await dbContext.Database.MigrateAsync();
        await CatalogSeeder.SeedAsync(dbContext, logger);
    }
}
