using System.Data;
using EnterpriseManagement.Application.Common.Interfaces.Auth;
using EnterpriseManagement.Domain.Exceptions;
using EnterpriseManagement.Persistence.Context;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace EnterpriseManagement.Persistence.Repositories;

/// <summary>
/// Executes atomic, set-based SQL operations for refresh-token family revocation
/// and monotonic BFF session activity updates.
/// </summary>
public sealed class AuthSessionStore : IAuthSessionStore
{
    private const int MaxDeadlockRetries = 3;

    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<AuthSessionStore> _logger;
    private bool _hasFailedRollback;

    public AuthSessionStore(
        ApplicationDbContext dbContext,
        ILogger<AuthSessionStore> logger)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<(int RevokedTokens, int RevokedSessions)> RevokeFamilyAsync(
        int familyId,
        DateTime revokedAtUtc,
        string reason,
        string? revokedByIp,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCorrupted();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(familyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        for (int attempt = 1; attempt <= MaxDeadlockRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using IDbContextTransaction transaction =
                await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            try
            {
                int revokedTokens = await _dbContext.RefreshTokens
                    .IgnoreQueryFilters()
                    .Where(rt => rt.FamilyId == familyId && rt.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(rt => rt.RevokedAtUtc, revokedAtUtc)
                            .SetProperty(rt => rt.RevokedByIp, revokedByIp)
                            .SetProperty(rt => rt.RevokedReason, reason),
                        cancellationToken);

                int revokedSessions = await _dbContext.UserSessions
                    .IgnoreQueryFilters()
                    .Where(s => s.RevokedAtUtc == null &&
                                _dbContext.RefreshTokens
                                    .IgnoreQueryFilters()
                                    .Any(rt => rt.FamilyId == familyId && rt.Id == s.RefreshTokenId))
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(s => s.RevokedAtUtc, revokedAtUtc)
                            .SetProperty(s => s.RevokedReason, reason),
                        cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return (revokedTokens, revokedSessions);
            }
            catch (Exception ex) when (IsSqlDeadlock(ex) && attempt < MaxDeadlockRetries)
            {
                _logger.LogWarning(
                    "AuthSessionStoreDeadlockRetry: FamilyId={FamilyId}, Attempt={Attempt}, SqlError=1205",
                    familyId,
                    attempt);

                bool rolledBack = await SafeRollbackAsync(transaction);
                if (!rolledBack)
                {
                    throw;
                }
            }
            catch (Exception ex) when (IsSqlDeadlock(ex))
            {
                await SafeRollbackAsync(transaction);
                throw new TransientDatabaseException(
                    "Database deadlock occurred while revoking the refresh token family.",
                    ex);
            }
            catch
            {
                await SafeRollbackAsync(transaction);
                throw;
            }
        }

        throw new InvalidOperationException("Unreachable family revocation retry termination.");
    }

    public async Task<bool> TouchSessionActivityAsync(
        int userSessionId,
        DateTime accessedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCorrupted();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userSessionId);

        if (accessedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Activity timestamp must be in UTC.", nameof(accessedAtUtc));
        }

        int updatedRows = await _dbContext.UserSessions
            .Where(s => s.Id == userSessionId &&
                        s.RevokedAtUtc == null &&
                        s.LastAccessedAtUtc < accessedAtUtc)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(s => s.LastAccessedAtUtc, accessedAtUtc),
                cancellationToken);

        return updatedRows > 0;
    }

    private void ThrowIfCorrupted()
    {
        if (_hasFailedRollback)
        {
            throw new InvalidOperationException(
                "This AuthSessionStore cannot be reused after a failed transaction rollback.");
        }
    }

    private static bool IsSqlDeadlock(Exception? exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 })
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> SafeRollbackAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            return true;
        }
        catch
        {
            _hasFailedRollback = true;
            _dbContext.ChangeTracker.Clear();
            return false;
        }
    }
}
