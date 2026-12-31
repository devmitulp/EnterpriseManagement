namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Categorizes internal refresh-token validation and rotation failure outcomes.
/// </summary>
public enum RefreshTokenFailureReason
{
    None = 0,
    InvalidToken = 1,
    Expired = 2,
    Revoked = 3,
    TokenReused = 4,
    AbsoluteLifetimeExceeded = 5,
    IdleTimeoutExceeded = 6,
    SessionRevoked = 7,
    UserInactive = 8,
    ConcurrencyConflict = 9,
    DataProtectionFailure = 10,
    TransientFailure = 11
}
