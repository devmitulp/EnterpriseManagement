namespace EnterpriseManagement.Domain.Common;

/// <summary>
/// Base entity with a strongly typed identifier and EF Core proxy-aware equality.
/// </summary>
public abstract class BaseEntity<TId>
{
    public TId Id { get; protected set; } = default!;

    protected BaseEntity()
    {
    }

    protected BaseEntity(TId id)
    {
        Id = id;
    }

    public bool IsTransient()
    {
        return EqualityComparer<TId>.Default.Equals(Id, default!);
    }

    public override bool Equals(object? obj)
    {
        if (obj is not BaseEntity<TId> other)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (GetUnproxiedType(GetType()) != GetUnproxiedType(other.GetType()))
        {
            return false;
        }

        if (IsTransient() || other.IsTransient())
        {
            return false;
        }

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    /// <summary>
    /// Returns a stable hash code based on the unproxied entity type so hash codes remain
    /// invariant across transient-to-persisted ID assignment and match for equal entities.
    /// </summary>
    public override int GetHashCode()
    {
        return GetUnproxiedType(GetType()).GetHashCode();
    }

    public static bool operator ==(BaseEntity<TId>? left, BaseEntity<TId>? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(BaseEntity<TId>? left, BaseEntity<TId>? right)
    {
        return !Equals(left, right);
    }

    private static Type GetUnproxiedType(Type type)
    {
        return type.Namespace == "Castle.Proxies" && type.BaseType is not null
            ? type.BaseType
            : type;
    }
}
