using EnterpriseManagement.Domain.Common;

namespace EnterpriseManagement.Domain.Entities;

/// <summary>
/// Enterprise role entity with UTC audit metadata and soft-delete support.
/// </summary>
public class Role : AuditableEntity<int>
{
    public string Name { get; set; } = string.Empty;

    public string NormalizedName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public ICollection<UserRole> UserRoles { get; } = new List<UserRole>();
}
