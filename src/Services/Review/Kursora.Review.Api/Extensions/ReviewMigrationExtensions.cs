using Kursora.Review.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Review.Api.Extensions;

public static class ReviewMigrationExtensions
{
    public static async Task MigrateAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ReviewDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
