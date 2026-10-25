using Kursora.Identity.Infrastructure.Persistence;
using Kursora.Identity.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Identity.Api.Extensions;

public static class IdentityMigrationExtensions
{
    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityMigration");
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        await dbContext.Database.MigrateAsync();
        await IdentitySeeder.SeedAsync(scope.ServiceProvider, logger);
    }
}
