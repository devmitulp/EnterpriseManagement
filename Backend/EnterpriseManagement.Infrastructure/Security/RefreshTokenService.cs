using System.Buffers.Text;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using EnterpriseManagement.Application.Common.Interfaces;
using EnterpriseManagement.Application.Common.Interfaces.Auth;
using EnterpriseManagement.Application.Common.Models.Auth;
using EnterpriseManagement.Domain.Entities;
using EnterpriseManagement.Domain.Exceptions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseManagement.Infrastructure.Security;

/// <summary>
/// Implements custom refresh-token generation, SHA-256 hashing, atomic rotation,
/// family tracking, reuse detection, and DataProtection-secured BFF session synchronization.
/// </summary>
public sealed class RefreshTokenService : IRefreshTokenService
{
    private const string ProtectorPurpose = "EnterpriseManagement.Auth.SessionTokens.v1";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuthSessionStore _authSessionStore;
    private readonly ITokenService _tokenService;
    private readonly IDataProtector _dataProtector;
    private readonly RefreshTokenSettings _settings;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(
        IUnitOfWork unitOfWork,
        IAuthSessionStore authSessionStore,
        ITokenService tokenService,
        IDataProtectionProvider dataProtectionProvider,
        IOptions<RefreshTokenSettings> refreshTokenOptions,
        ILogger<RefreshTokenService> logger)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(authSessionStore);
        ArgumentNullException.ThrowIfNull(tokenService);
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);
        ArgumentNullException.ThrowIfNull(refreshTokenOptions);
        ArgumentNullException.ThrowIfNull(refreshTokenOptions.Value);
        ArgumentNullException.ThrowIfNull(logger);

        _unitOfWork = unitOfWork;
        _authSessionStore = authSessionStore;
        _tokenService = tokenService;
        _dataProtector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _settings = refreshTokenOptions.Value;
        _logger = logger;
    }

    public async Task<SessionTokenResult> CreateInitialSessionTokensAsync(
        InitialSessionTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.UserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DisplayName);
        ArgumentNullException.ThrowIfNull(request.Roles);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionTokenHash);

        DateTime utcNow = DateTime.UtcNow;
        DateTime absoluteExpiresAtUtc = utcNow.AddDays(_settings.AbsoluteLifetimeDays);
        DateTime tokenExpiresAtUtc = CapToAbsoluteExpiry(utcNow.AddDays(_settings.IdleTimeoutDays), absoluteExpiresAtUtc);

        AccessTokenResult accessTokenResult = _tokenService.GenerateAccessToken(
            new AccessTokenRequest(request.UserId, request.Email, request.DisplayName, request.Roles));

        string rawRefreshToken = GenerateRawToken();
        string tokenHash = ComputeSha256Hex(rawRefreshToken);

        string protectedAccessToken = _dataProtector.Protect(accessTokenResult.AccessToken);
        string protectedRefreshToken = _dataProtector.Protect(rawRefreshToken);

        IRepository<RefreshToken> refreshTokenRepo = _unitOfWork.Repository<RefreshToken>();
        IRepository<UserSession> sessionRepo = _unitOfWork.Repository<UserSession>();

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            RefreshToken initialToken = new()
            {
                UserId = request.UserId,
                FamilyId = 0,
                TokenHash = tokenHash,
                CreatedAtUtc = utcNow,
                ExpiresAtUtc = tokenExpiresAtUtc,
                CreatedByIp = request.IpAddress,
                UserAgent = request.UserAgent
            };

            await refreshTokenRepo.AddAsync(initialToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            initialToken.FamilyId = initialToken.Id;
            refreshTokenRepo.Update(initialToken);

            UserSession session = new()
            {
                UserId = request.UserId,
                SessionTokenHash = request.SessionTokenHash,
                AccessToken = protectedAccessToken,
                AccessTokenExpiresAtUtc = accessTokenResult.ExpiresAtUtc,
                RefreshToken = protectedRefreshToken,
                RefreshTokenId = initialToken.Id,
                ExpiresAtUtc = absoluteExpiresAtUtc,
                CreatedAtUtc = utcNow,
                LastAccessedAtUtc = utcNow,
                CreatedByIp = request.IpAddress,
                UserAgent = request.UserAgent
            };

            await sessionRepo.AddAsync(session, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            _logger.LogInformation(
                "RefreshTokenGenerated: UserId={UserId}, RefreshTokenId={RefreshTokenId}, FamilyId={FamilyId}, UserSessionId={UserSessionId}",
                request.UserId,
                initialToken.Id,
                initialToken.FamilyId,
                session.Id);

            return new SessionTokenResult(
                session.Id,
                initialToken.Id,
                initialToken.FamilyId,
                accessTokenResult.ExpiresAtUtc,
                absoluteExpiresAtUtc);
        }
        catch
        {
            await SafeRollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<RefreshTokenRotationResult> RotateAsync(
        RefreshTokenRotationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsValidRawTokenFormat(request.RawRefreshToken))
        {
            _logger.LogWarning("RefreshTokenRotationFailed: Reason={Reason}", RefreshTokenFailureReason.InvalidToken);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.InvalidToken);
        }

        string tokenHash = ComputeSha256Hex(request.RawRefreshToken);
        IRepository<RefreshToken> refreshTokenRepo = _unitOfWork.Repository<RefreshToken>();
        RefreshToken? existingToken = await refreshTokenRepo.FirstOrDefaultAsync(
            rt => rt.TokenHash == tokenHash,
            cancellationToken);

        if (existingToken is null)
        {
            _logger.LogWarning("RefreshTokenRotationFailed: Reason={Reason}", RefreshTokenFailureReason.InvalidToken);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.InvalidToken);
        }

        if (existingToken.RevokedAtUtc is not null || existingToken.ReplacedByTokenId is not null)
        {
            _logger.LogWarning(
                "RefreshTokenReuseDetected: UserId={UserId}, RefreshTokenId={RefreshTokenId}, FamilyId={FamilyId}, IpAddress={IpAddress}",
                existingToken.UserId,
                existingToken.Id,
                existingToken.FamilyId,
                request.IpAddress);

            await RevokeFamilyInternalAsync(
                existingToken.FamilyId,
                "Token reuse detected",
                request.IpAddress,
                cancellationToken);

            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.TokenReused);
        }

        IRepository<UserSession> sessionRepo = _unitOfWork.Repository<UserSession>();
        UserSession? session = await sessionRepo.FirstOrDefaultAsync(
            s => s.RefreshTokenId == existingToken.Id,
            cancellationToken);

        if (session is null || session.RevokedAtUtc is not null)
        {
            _logger.LogWarning(
                "RefreshTokenRotationFailed: Reason={Reason}, UserId={UserId}, FamilyId={FamilyId}",
                RefreshTokenFailureReason.SessionRevoked,
                existingToken.UserId,
                existingToken.FamilyId);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.SessionRevoked);
        }

        DateTime utcNow = DateTime.UtcNow;

        if (utcNow >= session.ExpiresAtUtc)
        {
            _logger.LogInformation(
                "RefreshTokenAbsoluteLifetimeExceeded: UserId={UserId}, FamilyId={FamilyId}, UserSessionId={UserSessionId}",
                existingToken.UserId,
                existingToken.FamilyId,
                session.Id);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.AbsoluteLifetimeExceeded);
        }

        if (utcNow >= session.LastAccessedAtUtc.AddDays(_settings.IdleTimeoutDays))
        {
            _logger.LogInformation(
                "RefreshTokenIdleTimeoutExceeded: UserId={UserId}, FamilyId={FamilyId}, UserSessionId={UserSessionId}",
                existingToken.UserId,
                existingToken.FamilyId,
                session.Id);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.IdleTimeoutExceeded);
        }

        if (utcNow >= existingToken.ExpiresAtUtc)
        {
            _logger.LogInformation(
                "RefreshTokenExpired: UserId={UserId}, RefreshTokenId={RefreshTokenId}, FamilyId={FamilyId}",
                existingToken.UserId,
                existingToken.Id,
                existingToken.FamilyId);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.Expired);
        }

        User? user = await _unitOfWork.Repository<User>().GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null || !user.IsActive || user.IsDeleted)
        {
            _logger.LogWarning(
                "RefreshTokenRotationFailed: Reason={Reason}, UserId={UserId}, FamilyId={FamilyId}",
                RefreshTokenFailureReason.UserInactive,
                existingToken.UserId,
                existingToken.FamilyId);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.UserInactive);
        }

        IReadOnlyList<string> roles = await GetActiveRoleNamesAsync(user.Id, cancellationToken);
        string displayName = $"{user.FirstName} {user.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = user.Username;
        }

        AccessTokenResult newAccessToken = _tokenService.GenerateAccessToken(
            new AccessTokenRequest(user.Id, user.Email, displayName, roles));

        string newRawRefreshToken = GenerateRawToken();
        string newTokenHash = ComputeSha256Hex(newRawRefreshToken);

        string protectedAccessToken;
        string protectedRefreshToken;
        try
        {
            protectedAccessToken = _dataProtector.Protect(newAccessToken.AccessToken);
            protectedRefreshToken = _dataProtector.Protect(newRawRefreshToken);
        }
        catch (CryptographicException ex)
        {
            _logger.LogError(
                ex,
                "RefreshTokenRotationFailed: Reason={Reason}, UserId={UserId}, FamilyId={FamilyId}",
                RefreshTokenFailureReason.DataProtectionFailure,
                user.Id,
                existingToken.FamilyId);
            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.DataProtectionFailure);
        }

        DateTime newTokenExpiresAtUtc = CapToAbsoluteExpiry(utcNow.AddDays(_settings.IdleTimeoutDays), session.ExpiresAtUtc);
        RefreshToken replacementToken = new()
        {
            UserId = user.Id,
            FamilyId = existingToken.FamilyId,
            TokenHash = newTokenHash,
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = newTokenExpiresAtUtc,
            CreatedByIp = request.IpAddress,
            UserAgent = request.UserAgent
        };

        bool commitAttempted = false;
        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            await refreshTokenRepo.AddAsync(replacementToken, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            existingToken.RevokedAtUtc = utcNow;
            existingToken.RevokedByIp = request.IpAddress;
            existingToken.RevokedReason = "Rotated";
            existingToken.ReplacedByTokenId = replacementToken.Id;
            refreshTokenRepo.Update(existingToken);

            session.RefreshTokenId = replacementToken.Id;
            session.RefreshToken = protectedRefreshToken;
            session.AccessToken = protectedAccessToken;
            session.AccessTokenExpiresAtUtc = newAccessToken.ExpiresAtUtc;
            session.LastAccessedAtUtc = utcNow;
            sessionRepo.Update(session);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            commitAttempted = true;
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            _logger.LogInformation(
                "RefreshTokenRotationSucceeded: UserId={UserId}, OldTokenId={OldTokenId}, NewTokenId={NewTokenId}, FamilyId={FamilyId}, UserSessionId={UserSessionId}",
                user.Id,
                existingToken.Id,
                replacementToken.Id,
                existingToken.FamilyId,
                session.Id);

            return RefreshTokenRotationResult.Success(
                session.Id,
                replacementToken.Id,
                existingToken.FamilyId,
                newAccessToken.ExpiresAtUtc);
        }
        catch (ConcurrencyException ex)
        {
            await SafeRollbackAsync(cancellationToken);

            _logger.LogWarning(
                ex,
                "RefreshTokenConcurrencyConflict: UserId={UserId}, RefreshTokenId={RefreshTokenId}, FamilyId={FamilyId}",
                existingToken.UserId,
                existingToken.Id,
                existingToken.FamilyId);

            RefreshToken? latest = await refreshTokenRepo.FirstOrDefaultAsync(
                rt => rt.Id == existingToken.Id,
                cancellationToken);

            if (latest is not null && (latest.RevokedAtUtc is not null || latest.ReplacedByTokenId is not null))
            {
                await RevokeFamilyInternalAsync(
                    existingToken.FamilyId,
                    "Concurrent token reuse detected",
                    request.IpAddress,
                    cancellationToken);

                return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.TokenReused);
            }

            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.ConcurrencyConflict);
        }
        catch (TransientDatabaseException ex)
        {
            await SafeRollbackAsync(cancellationToken);

            if (commitAttempted && replacementToken.Id > 0)
            {
                try
                {
                    RefreshToken? latest = await refreshTokenRepo.FirstOrDefaultAsync(
                        rt => rt.Id == existingToken.Id,
                        cancellationToken);

                    if (latest is not null && latest.ReplacedByTokenId == replacementToken.Id)
                    {
                        _logger.LogInformation(
                            "RefreshTokenRotationSucceeded (recovered after ambiguous commit): UserId={UserId}, OldTokenId={OldTokenId}, NewTokenId={NewTokenId}, FamilyId={FamilyId}, UserSessionId={UserSessionId}",
                            user.Id,
                            existingToken.Id,
                            replacementToken.Id,
                            existingToken.FamilyId,
                            session.Id);

                        return RefreshTokenRotationResult.Success(
                            session.Id,
                            replacementToken.Id,
                            existingToken.FamilyId,
                            newAccessToken.ExpiresAtUtc);
                    }

                    if (latest is not null && (latest.ReplacedByTokenId is not null || latest.RevokedAtUtc is not null))
                    {
                        return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.TokenReused);
                    }
                }
                catch (Exception requeryEx)
                {
                    _logger.LogWarning(
                        requeryEx,
                        "RefreshTokenAmbiguousCommitRequeryFailed: UserId={UserId}, RefreshTokenId={RefreshTokenId}, FamilyId={FamilyId}",
                        existingToken.UserId,
                        existingToken.Id,
                        existingToken.FamilyId);
                }
            }

            _logger.LogWarning(
                ex,
                "RefreshTokenRotationFailed: Reason={Reason}, UserId={UserId}, RefreshTokenId={RefreshTokenId}, FamilyId={FamilyId}",
                RefreshTokenFailureReason.TransientFailure,
                existingToken.UserId,
                existingToken.Id,
                existingToken.FamilyId);

            return RefreshTokenRotationResult.Failure(RefreshTokenFailureReason.TransientFailure);
        }
        catch
        {
            await SafeRollbackAsync(cancellationToken);
            throw;
        }
    }

    public Task RevokeFamilyAsync(
        int familyId,
        string reason,
        string? revokedByIp,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(familyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        return RevokeFamilyInternalAsync(familyId, reason, revokedByIp, cancellationToken);
    }

    public Task<bool> TouchSessionActivityAsync(
        int userSessionId,
        DateTime accessedAtUtc,
        CancellationToken cancellationToken = default)
    {
        return _authSessionStore.TouchSessionActivityAsync(userSessionId, accessedAtUtc, cancellationToken);
    }

    private async Task RevokeFamilyInternalAsync(
        int familyId,
        string reason,
        string? revokedByIp,
        CancellationToken cancellationToken)
    {
        DateTime utcNow = DateTime.UtcNow;
        (int revokedTokens, int revokedSessions) = await _authSessionStore.RevokeFamilyAsync(
            familyId,
            utcNow,
            reason,
            revokedByIp,
            cancellationToken);

        if (revokedTokens > 0 || revokedSessions > 0)
        {
            _logger.LogWarning(
                "RefreshTokenFamilyRevoked: FamilyId={FamilyId}, RevokedTokens={RevokedTokens}, RevokedSessions={RevokedSessions}, Reason={Reason}",
                familyId,
                revokedTokens,
                revokedSessions,
                reason);
        }
    }

    private async Task<IReadOnlyList<string>> GetActiveRoleNamesAsync(int userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserRole> userRoles = await _unitOfWork.Repository<UserRole>().FindAsync(
            ur => ur.UserId == userId,
            cancellationToken);

        if (userRoles.Count == 0)
        {
            return [];
        }

        List<int> roleIds = userRoles.Select(ur => ur.RoleId).Distinct().ToList();
        IReadOnlyList<Role> roles = await _unitOfWork.Repository<Role>().FindAsync(
            r => roleIds.Contains(r.Id),
            cancellationToken);

        return roles.Select(r => r.Name).ToList();
    }

    private bool IsValidRawTokenFormat(string? rawToken)
    {
        if (string.IsNullOrEmpty(rawToken))
        {
            return false;
        }

        int expectedEncodedLength = ((_settings.TokenByteLength * 8) + 5) / 6;
        if (rawToken.Length != expectedEncodedLength)
        {
            return false;
        }

        Span<byte> decodeBuffer = stackalloc byte[_settings.TokenByteLength];
        try
        {
            return Base64Url.TryDecodeFromChars(rawToken, decodeBuffer, out int bytesWritten) &&
                   bytesWritten == _settings.TokenByteLength;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private string GenerateRawToken()
    {
        byte[] randomBytes = RandomNumberGenerator.GetBytes(_settings.TokenByteLength);
        return Base64Url.EncodeToString(randomBytes);
    }

    private static string ComputeSha256Hex(string rawToken)
    {
        Span<byte> hashBytes = stackalloc byte[32];
        int maxUtf8Bytes = Encoding.UTF8.GetMaxByteCount(rawToken.Length);
        Span<byte> utf8Bytes = maxUtf8Bytes <= 512
            ? stackalloc byte[maxUtf8Bytes]
            : new byte[maxUtf8Bytes];

        int written = Encoding.UTF8.GetBytes(rawToken, utf8Bytes);
        SHA256.HashData(utf8Bytes[..written], hashBytes);
        return Convert.ToHexStringLower(hashBytes);
    }

    private static DateTime CapToAbsoluteExpiry(DateTime candidateUtc, DateTime absoluteExpiresAtUtc)
    {
        return candidateUtc <= absoluteExpiresAtUtc ? candidateUtc : absoluteExpiresAtUtc;
    }

    private async Task SafeRollbackAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
        }
        catch
        {
            // Preserve the original failure when rollback also fails.
        }
    }
}
