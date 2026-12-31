namespace EnterpriseManagement.Application.Common.Interfaces.Auth;

/// <summary>
/// Provides set-based, concurrency-safe persistence operations for refresh-token family
/// revocation and BFF session activity updates.
/// </summary>
public interface IAuthSessionStore
{
    Task<(int RevokedTokens, int RevokedSessions)> RevokeFamilyAsync(
        int familyId,
        DateTime revokedAtUtc,
        string reason,
        string? revokedByIp,
        CancellationToken cancellationToken = default);

    Task<bool> TouchSessionActivityAsync(
        int userSessionId,
        DateTime accessedAtUtc,
        CancellationToken cancellationToken = default);
}
