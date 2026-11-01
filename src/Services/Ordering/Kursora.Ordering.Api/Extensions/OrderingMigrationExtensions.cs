using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Ordering.Api.Extensions;

public static class OrderingMigrationExtensions
{
    public static async Task MigrateAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
