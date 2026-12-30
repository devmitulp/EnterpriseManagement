using EnterpriseManagement.Domain.Common;

namespace EnterpriseManagement.Domain.Entities;

/// <summary>
/// Persisted refresh token metadata supporting SHA-256 token hashing,
/// integer-based family tracking, rotation, and reuse detection.
/// </summary>
public class RefreshToken : BaseEntity<int>
{
    public int UserId { get; set; }

    public int FamilyId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string? CreatedByIp { get; set; }

    public string? UserAgent { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? RevokedByIp { get; set; }

    public string? RevokedReason { get; set; }

    public int? ReplacedByTokenId { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public User User { get; set; } = null!;

    public RefreshToken? ReplacedByToken { get; set; }
}
