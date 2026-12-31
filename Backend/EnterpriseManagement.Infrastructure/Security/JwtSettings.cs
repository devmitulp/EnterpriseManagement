namespace EnterpriseManagement.Infrastructure.Security;

/// <summary>
/// Strongly typed JWT configuration options bound from the <c>JwtSettings</c> configuration section.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SigningKey { get; init; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; init; } = 15;
}
