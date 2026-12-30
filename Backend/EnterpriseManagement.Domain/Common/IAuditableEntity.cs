namespace EnterpriseManagement.Domain.Common;

/// <summary>
/// Contract for entities tracking UTC creation and modification audit metadata.
/// </summary>
public interface IAuditableEntity
{
    DateTime CreatedDate { get; }

    string? CreatedBy { get; }

    DateTime? ModifiedDate { get; }

    string? ModifiedBy { get; }
}
