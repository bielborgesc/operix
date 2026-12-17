using Operix.Application.Interfaces;

namespace Operix.Tests.Support;

/// <summary>Runs the work directly; transactions are covered by the integration tests.</summary>
public class ImmediateUnitOfWork : IUnitOfWork
{
    public int Calls { get; private set; }

    public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, CancellationToken ct = default)
    {
        Calls++;
        return work();
    }
}
