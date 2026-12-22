namespace Operix.Application.Interfaces;

/// <summary>
/// Runs several repository calls as one database transaction: either everything is saved or nothing is.
/// </summary>
public interface IUnitOfWork
{
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default);
}
