namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Metadata returned after creating an initial server-side BFF session and refresh token family.
/// </summary>
public sealed record SessionTokenResult(
    int UserSessionId,
    int RefreshTokenId,
    int FamilyId,
    DateTime AccessTokenExpiresAtUtc,
    DateTime SessionExpiresAtUtc);
