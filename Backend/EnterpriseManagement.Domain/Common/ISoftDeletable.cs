namespace EnterpriseManagement.Domain.Common;

/// <summary>
/// Contract for entities supporting soft deletion with UTC audit metadata.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }

    DateTime? DeletedDate { get; }

    string? DeletedBy { get; }
}
