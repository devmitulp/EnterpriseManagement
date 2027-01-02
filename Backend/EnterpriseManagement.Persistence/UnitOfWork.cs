using System.Collections.Concurrent;
using System.Data;
using EnterpriseManagement.Application.Common.Interfaces;
using EnterpriseManagement.Domain.Exceptions;
using EnterpriseManagement.Persistence.Context;
using EnterpriseManagement.Persistence.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EnterpriseManagement.Persistence;

/// <summary>
/// Coordinates repository instances, persistence commits, and database transactions
/// over a shared <see cref="ApplicationDbContext"/> instance.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ConcurrentDictionary<Type, object> _repositories = new();
    private IDbContextTransaction? _currentTransaction;
    private bool _disposed;
    private bool _hasFailedRollback;

    public UnitOfWork(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public IRepository<TEntity> Repository<TEntity>()
        where TEntity : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        object repository = _repositories.GetOrAdd(
            typeof(TEntity),
            _ => new GenericRepository<TEntity>(_dbContext));

        return (IRepository<TEntity>)repository;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ThrowIfCorrupted();

        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(
                "A concurrency conflict occurred while persisting changes.",
                ex);
        }
        catch (Exception ex) when (IsSqlDeadlock(ex))
        {
            throw new TransientDatabaseException(
                "A database deadlock occurred while persisting changes.",
                ex);
        }
    }

    private static readonly HashSet<int> TransientSqlErrorNumbers =
    [
        -2,     // Timeout expired
        -1,     // Connection broken / transport error
        20,     // SQL Server instance does not support encryption
        64,     // Error occurred on login
        233,    // Connection initialization error
        10053,  // Transport-level error (software caused connection abort)
        10054,  // Transport-level error (connection forcibly closed by remote host)
        10060,  // Network or instance-specific error
        10928,  // Azure SQL resource limit
        10929,  // Azure SQL resource limit
        40143,  // Connection could not be initialized
        40197,  // Service encountered an error processing request
        40501,  // Service is currently busy
        40613,  // Database unavailable
        49918,  // Cannot process request (insufficient resources)
        49919,  // Cannot process create/update request
        49920   // Cannot process request (too many operations)
    ];

    internal static bool IsSqlDeadlock(Exception? exception)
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

    internal static bool IsTransientSqlFailure(Exception? exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlEx && TransientSqlErrorNumbers.Contains(sqlEx.Number))
            {
                return true;
            }

            if (current is IOException or TimeoutException)
            {
                return true;
            }
        }

        return false;
    }

    public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
    }

    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ThrowIfCorrupted();

        if (_currentTransaction is not null)
        {
            throw new InvalidOperationException("A database transaction is already in progress.");
        }

        _currentTransaction = await _dbContext.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        IDbContextTransaction transaction = _currentTransaction
            ?? throw new InvalidOperationException("No active database transaction to commit.");

        Exception? primaryException = null;
        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex) when (IsTransientSqlFailure(ex))
        {
            TransientDatabaseException transientException = new(
                "A transient database error occurred while committing the transaction.",
                ex);
            primaryException = transientException;
            throw transientException;
        }
        catch (Exception ex)
        {
            primaryException = ex;
            throw;
        }
        finally
        {
            await CleanupTransactionAsync(transaction, primaryException);
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        IDbContextTransaction transaction = _currentTransaction
            ?? throw new InvalidOperationException("No active database transaction to roll back.");

        Exception? primaryException = null;
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _hasFailedRollback = true;
            primaryException = ex;
            throw;
        }
        finally
        {
            _dbContext.ChangeTracker.Clear();
            await CleanupTransactionAsync(transaction, primaryException);
        }
    }

    private void ThrowIfCorrupted()
    {
        if (_hasFailedRollback)
        {
            throw new InvalidOperationException(
                "This UnitOfWork cannot be reused after a failed transaction rollback.");
        }
    }

    /// <summary>
    /// Releases any active database transaction and clears the repository cache.
    /// <see cref="ApplicationDbContext"/> is owned and disposed by the DI container.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        IDbContextTransaction? transaction = _currentTransaction;
        _currentTransaction = null;

        try
        {
            transaction?.Dispose();
        }
        finally
        {
            _repositories.Clear();
        }
    }

    /// <summary>
    /// Asynchronously releases any active database transaction and clears the repository cache.
    /// <see cref="ApplicationDbContext"/> is owned and disposed by the DI container.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        IDbContextTransaction? transaction = _currentTransaction;
        _currentTransaction = null;

        try
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
        finally
        {
            _repositories.Clear();
        }
    }

    private async ValueTask CleanupTransactionAsync(
        IDbContextTransaction transaction,
        Exception? primaryException)
    {
        _currentTransaction = null;

        try
        {
            await transaction.DisposeAsync();
        }
        catch when (primaryException is not null)
        {
            // Preserve the original commit/rollback exception if transaction disposal also fails.
        }
    }
}
