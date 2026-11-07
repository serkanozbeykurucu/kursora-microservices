using System.Linq.Expressions;
using Kursora.Core.Constants;
using Kursora.Core.Utilities;
using Kursora.Review.Domain.Abstract;
using Kursora.Review.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Infrastructure.Persistence;

public class ReviewDbContext : DbContext
{
    private readonly UserUtility _userUtility;

    public ReviewDbContext(DbContextOptions<ReviewDbContext> options, UserUtility userUtility) : base(options)
    {
        _userUtility = userUtility;
    }

    public DbSet<ReviewEntity> Reviews { get; set; }
    public DbSet<EnrollmentRecord> EnrollmentRecords { get; set; }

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

        modelBuilder.Entity<ReviewEntity>(entity =>
        {
            entity.ToTable("Reviews");
            entity.HasKey(review => review.Id);
            entity.Property(review => review.UserName).HasMaxLength(200).IsRequired();
            entity.Property(review => review.Comment).HasMaxLength(2000).IsRequired();
            entity.HasIndex(review => new { review.CourseId, review.UserId })
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(review => review.CourseId);
            entity.HasIndex(review => review.UserId);
        });

        modelBuilder.Entity<EnrollmentRecord>(entity =>
        {
            entity.ToTable("EnrollmentRecords");
            entity.HasKey(record => record.Id);
            entity.HasIndex(record => new { record.UserId, record.CourseId })
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(record => record.CourseId);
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
