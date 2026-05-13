namespace Operix.Application.Interfaces;

/// <summary>
/// Allows use cases to control transaction boundaries when multiple aggregates
/// must be persisted atomically.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Saves all pending changes tracked by EF Core.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitTransactionAsync(CancellationToken ct = default);
    Task RollbackTransactionAsync(CancellationToken ct = default);

    // Methods to stage entities without saving (for use inside a transaction)
    void Add<T>(T entity) where T : class;
}
