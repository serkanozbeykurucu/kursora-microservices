using System.Linq.Expressions;
using Kursora.Core.Constants;
using Kursora.Core.Utilities;
using Kursora.Ordering.Domain.Abstract;
using Kursora.Ordering.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Ordering.Infrastructure.Persistence;

public class OrderingDbContext : DbContext
{
    private readonly UserUtility _userUtility;

    public OrderingDbContext(DbContextOptions<OrderingDbContext> options, UserUtility userUtility) : base(options)
    {
        _userUtility = userUtility;
    }

    public DbSet<Cart> Carts { get; set; }
    public DbSet<CartItem> CartItems { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }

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

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(cart => cart.Id);
            entity.HasIndex(cart => cart.UserId).IsUnique().HasFilter("\"IsDeleted\" = false");

            entity.HasMany(cart => cart.Items)
                .WithOne(item => item.Cart)
                .HasForeignKey(item => item.CartId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Price).HasPrecision(18, 2);
            entity.Property(item => item.ThumbnailUrl).HasMaxLength(500);
            entity.HasIndex(item => new { item.CartId, item.CourseId }).IsUnique().HasFilter("\"IsDeleted\" = false");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.Property(order => order.OrderNumber).HasMaxLength(32).IsRequired();
            entity.Property(order => order.UserEmail).HasMaxLength(256).IsRequired();
            entity.Property(order => order.UserFullName).HasMaxLength(200).IsRequired();
            entity.Property(order => order.FailureReason).HasMaxLength(500);
            entity.Property(order => order.TotalAmount).HasPrecision(18, 2);
            entity.Property(order => order.Status).HasConversion<int>();
            entity.Property<uint>("xmin").IsRowVersion();

            entity.HasIndex(order => order.OrderNumber).IsUnique().HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(order => order.UserId);

            entity.HasMany(order => order.Items)
                .WithOne(item => item.Order)
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(order => order.Enrollments)
                .WithOne(enrollment => enrollment.Order)
                .HasForeignKey(enrollment => enrollment.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Price).HasPrecision(18, 2);
            entity.HasIndex(item => item.OrderId);
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.HasKey(enrollment => enrollment.Id);
            entity.HasIndex(enrollment => new { enrollment.UserId, enrollment.CourseId })
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(enrollment => enrollment.OrderId);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Key).HasMaxLength(128).IsRequired();
            entity.Property(record => record.ResponseBody).HasMaxLength(8000).IsRequired();
            entity.HasIndex(record => new { record.UserId, record.Key })
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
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
