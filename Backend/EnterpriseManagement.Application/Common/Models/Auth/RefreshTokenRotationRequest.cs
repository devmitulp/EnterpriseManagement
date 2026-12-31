namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Server-side input for rotating a refresh token and synchronizing the associated BFF session.
/// </summary>
public sealed record RefreshTokenRotationRequest(
    string RawRefreshToken,
    string? IpAddress,
    string? UserAgent);
