namespace EnterpriseManagement.Domain.Common;

/// <summary>
/// Base auditable entity tracking UTC creation, modification, and soft-delete metadata.
/// Creation, modification, and Persistence-driven soft-delete metadata are populated by
/// Persistence (Step 2.3 EF Core ChangeTracker interception), preventing arbitrary mutation
/// by Application or API callers.
/// </summary>
public abstract class AuditableEntity<TId> : BaseEntity<TId>, IAuditableEntity, ISoftDeletable
{
    protected AuditableEntity()
    {
    }

    protected AuditableEntity(TId id)
        : base(id)
    {
    }

    /// <summary>
    /// UTC timestamp when the entity was created. Populated exclusively by Persistence on insert.
    /// </summary>
    public DateTime CreatedDate { get; protected set; }

    public string? CreatedBy { get; protected set; }

    /// <summary>
    /// UTC timestamp when the entity was last modified. Populated exclusively by Persistence on update.
    /// </summary>
    public DateTime? ModifiedDate { get; protected set; }

    public string? ModifiedBy { get; protected set; }

    public bool IsDeleted { get; private set; }

    /// <summary>
    /// UTC timestamp when the entity was soft-deleted.
    /// </summary>
    public DateTime? DeletedDate { get; private set; }

    public string? DeletedBy { get; private set; }

    /// <summary>
    /// Intentional domain operation for explicit soft deletion; validates that
    /// <paramref name="deletedDateUtc"/> is in UTC before updating soft-delete metadata.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="deletedDateUtc"/> has <see cref="DateTimeKind.Local"/> or
    /// <see cref="DateTimeKind.Unspecified"/>.
    /// </exception>
    public void MarkAsDeleted(DateTime deletedDateUtc, string? deletedBy)
    {
        if (deletedDateUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Soft-delete timestamp must be in UTC (DateTimeKind.Utc).",
                nameof(deletedDateUtc));
        }

        IsDeleted = true;
        DeletedDate = deletedDateUtc;
        DeletedBy = deletedBy;
    }
}
