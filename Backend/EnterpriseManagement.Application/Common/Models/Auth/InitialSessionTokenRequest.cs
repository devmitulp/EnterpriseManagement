namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Input payload for issuing an initial refresh token family, access token, and BFF user session.
/// </summary>
public sealed record InitialSessionTokenRequest(
    int UserId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles,
    string SessionTokenHash,
    string? IpAddress,
    string? UserAgent);
