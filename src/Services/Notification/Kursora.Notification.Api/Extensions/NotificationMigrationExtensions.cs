using Kursora.Notification.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Notification.Api.Extensions;

public static class NotificationMigrationExtensions
{
    public static async Task MigrateAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
