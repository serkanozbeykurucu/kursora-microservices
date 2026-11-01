using System.Linq.Expressions;
using Kursora.Core.Constants;
using Kursora.Core.Utilities;
using Kursora.Notification.Domain.Abstract;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Infrastructure.Persistence;

public class NotificationDbContext : DbContext
{
    private readonly UserUtility _userUtility;

    public NotificationDbContext(DbContextOptions<NotificationDbContext> options, UserUtility userUtility) : base(options)
    {
        _userUtility = userUtility;
    }

    public DbSet<NotificationEntity> Notifications { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(IEntity).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var filter = Expression.Lambda(
                Expression.Equal(Expression.Property(parameter, nameof(IEntity.IsDeleted)), Expression.Constant(false)),
                parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }

        modelBuilder.Entity<NotificationEntity>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Title).HasMaxLength(200).IsRequired();
            entity.Property(notification => notification.Body).HasMaxLength(2000).IsRequired();
            entity.Property(notification => notification.Type).HasConversion<int>();
            entity.HasIndex(notification => notification.SourceEventId).IsUnique().HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(notification => notification.UserId);
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var currentUser = _userUtility.GetUserEmail() ?? SystemConstants.SystemUser;

        foreach (var entry in ChangeTracker.Entries<IEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.Id == Guid.Empty)
                    {
                        entry.Entity.Id = Guid.CreateVersion7();
                    }

                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = currentUser;
                    entry.Entity.IsDeleted = false;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = currentUser;
                    entry.Property(nameof(IEntity.CreatedAt)).IsModified = false;
                    entry.Property(nameof(IEntity.CreatedBy)).IsModified = false;
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
