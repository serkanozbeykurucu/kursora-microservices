using System.Linq.Expressions;
using Kursora.Catalog.Domain.Abstract;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Constants;
using Kursora.Core.Utilities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Kursora.Catalog.Infrastructure.Persistence;

public class CatalogDbContext : DbContext
{
    private readonly UserUtility _userUtility;

    public CatalogDbContext(DbContextOptions<CatalogDbContext> options, UserUtility userUtility) : base(options)
    {
        _userUtility = userUtility;
    }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Section> Sections { get; set; }
    public DbSet<Lesson> Lessons { get; set; }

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
            var filter = Expression.Lambda(Expression.Equal(Expression.Property(parameter, nameof(IEntity.IsDeleted)), Expression.Constant(false)), parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(100).IsRequired();
            entity.Property(category => category.Slug).HasMaxLength(120).IsRequired();
            entity.HasIndex(category => category.Slug).IsUnique().HasFilter("\"IsDeleted\" = false");
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.Property(course => course.Title).HasMaxLength(200).IsRequired();
            entity.Property(course => course.Slug).HasMaxLength(220).IsRequired();
            entity.Property(course => course.ShortDescription).HasMaxLength(500).IsRequired();
            entity.Property(course => course.Description).HasMaxLength(10000).IsRequired();
            entity.Property(course => course.Price).HasPrecision(18, 2);
            entity.Property(course => course.AverageRating).HasPrecision(3, 2);
            entity.Property(course => course.InstructorName).HasMaxLength(200).IsRequired();
            entity.Property(course => course.ThumbnailUrl).HasMaxLength(500);
            entity.Property(course => course.Status).HasConversion<int>();
            entity.Property(course => course.Level).HasConversion<int>();
            entity.Property<uint>("xmin").IsRowVersion();

            entity.HasIndex(course => course.Slug).IsUnique().HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(course => new { course.Status, course.CategoryId });
            entity.HasIndex(course => course.InstructorId);

            entity.HasOne(course => course.Category)
                .WithMany(category => category.Courses)
                .HasForeignKey(course => course.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Section>(entity =>
        {
            entity.HasKey(section => section.Id);
            entity.Property(section => section.Title).HasMaxLength(200).IsRequired();
            entity.HasIndex(section => new { section.CourseId, section.Order });

            entity.HasOne(section => section.Course)
                .WithMany(course => course.Sections)
                .HasForeignKey(section => section.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.HasKey(lesson => lesson.Id);
            entity.Property(lesson => lesson.Title).HasMaxLength(200).IsRequired();
            entity.Property(lesson => lesson.VideoUrl).HasMaxLength(500);
            entity.HasIndex(lesson => new { lesson.SectionId, lesson.Order });

            entity.HasOne(lesson => lesson.Section)
                .WithMany(section => section.Lessons)
                .HasForeignKey(lesson => lesson.SectionId)
                .OnDelete(DeleteBehavior.Restrict);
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
