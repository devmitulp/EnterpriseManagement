using EnterpriseManagement.Domain.Common;

namespace EnterpriseManagement.Domain.Entities;

/// <summary>
/// Enterprise user account entity with UTC audit metadata, soft-delete support,
/// and custom credential/lockout tracking.
/// </summary>
public class User : AuditableEntity<int>, IAggregateRoot
{
    public string Username { get; set; } = string.Empty;

    public string NormalizedUsername { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string NormalizedEmail { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public bool EmailConfirmed { get; set; }

    public int FailedLoginAttempts { get; set; }

    public DateTime? LockoutEndUtc { get; set; }

    public DateTime? LastLoginUtc { get; set; }

    public string SecurityStamp { get; set; } = string.Empty;

    public byte[] RowVersion { get; set; } = [];

    public ICollection<UserRole> UserRoles { get; } = new List<UserRole>();

    public ICollection<RefreshToken> RefreshTokens { get; } = new List<RefreshToken>();

    public ICollection<UserSession> UserSessions { get; } = new List<UserSession>();
}
