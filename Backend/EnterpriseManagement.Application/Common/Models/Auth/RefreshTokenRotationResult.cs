namespace EnterpriseManagement.Application.Common.Models.Auth;

/// <summary>
/// Structured outcome of a server-side refresh-token rotation attempt.
/// </summary>
public sealed record RefreshTokenRotationResult(
    bool Succeeded,
    RefreshTokenFailureReason FailureReason,
    int? UserSessionId = null,
    int? RefreshTokenId = null,
    int? FamilyId = null,
    DateTime? AccessTokenExpiresAtUtc = null)
{
    public static RefreshTokenRotationResult Success(
        int userSessionId,
        int refreshTokenId,
        int familyId,
        DateTime accessTokenExpiresAtUtc) =>
        new(true, RefreshTokenFailureReason.None, userSessionId, refreshTokenId, familyId, accessTokenExpiresAtUtc);

    public static RefreshTokenRotationResult Failure(RefreshTokenFailureReason reason) =>
        new(false, reason);
}
