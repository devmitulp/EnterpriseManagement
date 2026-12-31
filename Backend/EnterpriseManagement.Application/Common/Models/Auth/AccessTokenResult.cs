namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Represents a generated JWT access token and its UTC expiration metadata.
/// </summary>
public sealed record AccessTokenResult(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string TokenId);
