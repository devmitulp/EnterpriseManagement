using EnterpriseManagement.Application.Common.Models.Auth;

namespace EnterpriseManagement.Application.Common.Interfaces.Auth;

/// <summary>
/// Manages cryptographically secure refresh token creation, rotation, family tracking,
/// reuse detection, and server-side BFF session synchronization.
/// </summary>
public interface IRefreshTokenService
{
    Task<SessionTokenResult> CreateInitialSessionTokensAsync(
        InitialSessionTokenRequest request,
        CancellationToken cancellationToken = default);

    Task<RefreshTokenRotationResult> RotateAsync(
        RefreshTokenRotationRequest request,
        CancellationToken cancellationToken = default);

    Task RevokeFamilyAsync(
        int familyId,
        string reason,
        string? revokedByIp,
        CancellationToken cancellationToken = default);

    Task<bool> TouchSessionActivityAsync(
        int userSessionId,
        DateTime accessedAtUtc,
        CancellationToken cancellationToken = default);
}
