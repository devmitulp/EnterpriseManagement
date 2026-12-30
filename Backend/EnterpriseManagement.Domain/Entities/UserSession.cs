using EnterpriseManagement.Domain.Common;

namespace EnterpriseManagement.Domain.Entities;

/// <summary>
/// Server-side BFF session entity mapping an opaque session token hash
/// to server-side protected access and refresh tokens.
/// </summary>
public class UserSession : BaseEntity<int>
{
    public int UserId { get; set; }

    public string SessionTokenHash { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public DateTime AccessTokenExpiresAtUtc { get; set; }

    public string RefreshToken { get; set; } = string.Empty;

    public int RefreshTokenId { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime LastAccessedAtUtc { get; set; }

    public string? CreatedByIp { get; set; }

    public string? UserAgent { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? RevokedReason { get; set; }

    public User User { get; set; } = null!;

    public RefreshToken RefreshTokenNavigation { get; set; } = null!;
}
