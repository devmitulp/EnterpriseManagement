namespace EnterpriseManagement.Infrastructure.Security;

/// <summary>
/// Strongly typed configuration options for refresh token lifetimes and token entropy.
/// </summary>
public sealed class RefreshTokenSettings
{
    public const string SectionName = "RefreshTokenSettings";

    public int AbsoluteLifetimeDays { get; init; } = 30;

    public int IdleTimeoutDays { get; init; } = 7;

    public int TokenByteLength { get; init; } = 32;
}
