using System.Linq.Expressions;
using EnterpriseManagement.Application.Common.Interfaces;
using EnterpriseManagement.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EnterpriseManagement.Persistence.Context;

/// <summary>
/// Primary Entity Framework Core database context for EnterpriseManagement.
/// Enforces UTC timestamp persistence, automatic audit metadata population,
/// soft-delete interception, and assembly-based entity configuration discovery.
/// </summary>
public class ApplicationDbContext : DbContext
{
    private readonly ICurrentUserService? _currentUserService;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService? currentUserService = null)
        : base(options)
    {
        _currentUserService = currentUserService;
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();

        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        ApplySoftDeleteQueryFilters(modelBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditAndSoftDelete();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDelete();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAuditAndSoftDelete()
    {
        DateTime utcNow = DateTime.UtcNow;
        string? currentUserId = GetAuthenticatedUserId();

        List<EntityEntry> entries = ChangeTracker.Entries().ToList();

        foreach (EntityEntry entry in entries)
        {
            bool isAuditable = IsAuditableEntity(entry.Entity.GetType());
            bool isSoftDeletable = entry.Entity is ISoftDeletable;

            if (!isAuditable && !isSoftDeletable)
            {
                continue;
            }

            switch (entry.State)
            {
                case EntityState.Added when isAuditable:
                    entry.Property(nameof(AuditableEntity<Guid>.CreatedDate)).CurrentValue = utcNow;
                    if (currentUserId is not null)
                    {
                        entry.Property(nameof(AuditableEntity<Guid>.CreatedBy)).CurrentValue = currentUserId;
                    }

                    break;

                case EntityState.Modified when isAuditable:
                    SetModificationAudit(entry, utcNow, currentUserId);
                    break;

                case EntityState.Deleted when isSoftDeletable:
                    entry.State = EntityState.Modified;
                    if (isAuditable)
                    {
                        SetModificationAudit(entry, utcNow, currentUserId);
                    }

                    entry.Property(nameof(ISoftDeletable.IsDeleted)).CurrentValue = true;
                    entry.Property(nameof(ISoftDeletable.DeletedDate)).CurrentValue = utcNow;
                    if (currentUserId is not null)
                    {
                        entry.Property(nameof(ISoftDeletable.DeletedBy)).CurrentValue = currentUserId;
                    }

                    break;
            }
        }
    }

    private static void SetModificationAudit(EntityEntry entry, DateTime utcNow, string? currentUserId)
    {
        entry.Property(nameof(AuditableEntity<Guid>.CreatedDate)).IsModified = false;
        entry.Property(nameof(AuditableEntity<Guid>.CreatedBy)).IsModified = false;
        entry.Property(nameof(AuditableEntity<Guid>.ModifiedDate)).CurrentValue = utcNow;
        if (currentUserId is not null)
        {
            entry.Property(nameof(AuditableEntity<Guid>.ModifiedBy)).CurrentValue = currentUserId;
        }
    }

    private string? GetAuthenticatedUserId()
    {
        return _currentUserService is { IsAuthenticated: true } &&
               !string.IsNullOrWhiteSpace(_currentUserService.UserId)
            ? _currentUserService.UserId
            : null;
    }

    private static bool IsAuditableEntity(Type entityType)
    {
        Type? current = entityType;
        while (current is not null && current != typeof(object))
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(AuditableEntity<>))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static void ApplySoftDeleteQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType is not null ||
                entityType.IsOwned() ||
                !typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            ParameterExpression parameter = Expression.Parameter(entityType.ClrType, "entity");
            MemberExpression isDeletedProperty = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
            LambdaExpression filter = Expression.Lambda(Expression.Not(isDeletedProperty), parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }

    private static DateTime EnsureUtcForWrite(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                $"DateTime value '{value:O}' must have DateTimeKind.Utc (actual: {value.Kind}).",
                nameof(value));
        }

        return value;
    }

    private static DateTime SpecifyUtcOnRead(DateTime value)
    {
        return value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    private sealed class UtcDateTimeConverter()
        : ValueConverter<DateTime, DateTime>(
            value => EnsureUtcForWrite(value),
            value => SpecifyUtcOnRead(value));

    private sealed class NullableUtcDateTimeConverter()
        : ValueConverter<DateTime?, DateTime?>(
            value => value.HasValue ? EnsureUtcForWrite(value.Value) : null,
            value => value.HasValue ? SpecifyUtcOnRead(value.Value) : null);
}
