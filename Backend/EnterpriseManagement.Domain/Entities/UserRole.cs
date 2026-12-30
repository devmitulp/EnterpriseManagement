namespace EnterpriseManagement.Domain.Entities;

/// <summary>
/// Many-to-many join entity associating a <see cref="Entities.User"/> with a <see cref="Entities.Role"/>.
/// </summary>
public class UserRole
{
    public int UserId { get; set; }

    public int RoleId { get; set; }

    public DateTime AssignedDateUtc { get; set; }

    public int? AssignedByUserId { get; set; }

    public User User { get; set; } = null!;

    public Role Role { get; set; } = null!;

    public User? AssignedByUser { get; set; }
}
