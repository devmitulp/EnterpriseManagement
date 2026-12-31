using Microsoft.Extensions.Options;

namespace EnterpriseManagement.Infrastructure.Security;

/// <summary>
/// Validates <see cref="RefreshTokenSettings"/> at application startup.
/// </summary>
public sealed class RefreshTokenSettingsValidator : IValidateOptions<RefreshTokenSettings>
{
    private const int MinimumTokenByteLength = 32;
    private const int MaximumTokenByteLength = 128;

    public ValidateOptionsResult Validate(string? name, RefreshTokenSettings options)
    {
        if (options is null)
        {
            return ValidateOptionsResult.Fail("RefreshTokenSettings configuration section is missing.");
        }

        List<string> failures = [];

        if (options.AbsoluteLifetimeDays <= 0)
        {
            failures.Add("RefreshTokenSettings:AbsoluteLifetimeDays must be greater than zero.");
        }

        if (options.IdleTimeoutDays <= 0)
        {
            failures.Add("RefreshTokenSettings:IdleTimeoutDays must be greater than zero.");
        }
        else if (options.AbsoluteLifetimeDays > 0 && options.IdleTimeoutDays > options.AbsoluteLifetimeDays)
        {
            failures.Add("RefreshTokenSettings:IdleTimeoutDays cannot exceed AbsoluteLifetimeDays.");
        }

        if (options.TokenByteLength < MinimumTokenByteLength || options.TokenByteLength > MaximumTokenByteLength)
        {
            failures.Add(
                $"RefreshTokenSettings:TokenByteLength must be between {MinimumTokenByteLength} and {MaximumTokenByteLength} bytes.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
