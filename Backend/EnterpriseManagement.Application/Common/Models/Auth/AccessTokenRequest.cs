namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Authenticated user identity payload required to generate a JWT access token.
/// </summary>
public sealed record AccessTokenRequest(
    int UserId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles);
