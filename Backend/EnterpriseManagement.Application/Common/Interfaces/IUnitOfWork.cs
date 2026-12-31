using System.Data;

namespace EnterpriseManagement.Application.Common.Interfaces;

/// <summary>
/// Coordinates repository persistence and database transactions across a single unit of work.
/// Supports both synchronous and asynchronous disposal for EF Core resource cleanup.
/// </summary>
public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    IRepository<TEntity> Repository<TEntity>()
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts an explicit database transaction. Callers must either commit via
    /// <see cref="CommitTransactionAsync"/> or revert via <see cref="RollbackTransactionAsync"/>.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken = default);

    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
