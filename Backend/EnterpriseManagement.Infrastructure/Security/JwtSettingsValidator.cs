using Microsoft.Extensions.Options;

namespace EnterpriseManagement.Infrastructure.Security;

/// <summary>
/// Validates <see cref="JwtSettings"/> at application startup without exposing secret values.
/// </summary>
public sealed class JwtSettingsValidator : IValidateOptions<JwtSettings>
{
    private const int MinimumSigningKeyBytes = 32;
    private const int RequiredAccessTokenExpirationMinutes = 15;

    public ValidateOptionsResult Validate(string? name, JwtSettings options)
    {
        if (options is null)
        {
            return ValidateOptionsResult.Fail("JwtSettings configuration section is missing.");
        }

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("JwtSettings:Issuer must be configured.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("JwtSettings:Audience must be configured.");
        }

        if (options.AccessTokenExpirationMinutes != RequiredAccessTokenExpirationMinutes)
        {
            failures.Add($"JwtSettings:AccessTokenExpirationMinutes must be exactly {RequiredAccessTokenExpirationMinutes} minutes.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            failures.Add("JwtSettings:SigningKey must be configured via User Secrets, environment variables, or a secret store.");
        }
        else
        {
            try
            {
                byte[] decodedKey = Convert.FromBase64String(options.SigningKey);
                if (decodedKey.Length < MinimumSigningKeyBytes)
                {
                    failures.Add(
                        $"JwtSettings:SigningKey must decode to at least {MinimumSigningKeyBytes} bytes (256 bits); 64 bytes (512 bits) is recommended for HS256.");
                }
            }
            catch (FormatException)
            {
                failures.Add("JwtSettings:SigningKey must be a valid Base64-encoded cryptographic key.");
            }
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
