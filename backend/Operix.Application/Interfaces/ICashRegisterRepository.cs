using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface ICashRegisterRepository
{
    /// <summary>The open session with its movements and sales (with payments), or null.</summary>
    Task<CashRegisterSession?> GetOpenSessionAsync(Guid companyId, CancellationToken ct = default);
    Task<CashRegisterSession?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);

    /// <summary>
    /// Locks the company's open session row until the current transaction ends and returns its id,
    /// or null when no session is open. Sales, cancellations, movements and the closing take this
    /// lock first, so they run one at a time per register and always see each other's results.
    /// Must run inside IUnitOfWork.ExecuteInTransactionAsync.
    /// </summary>
    Task<Guid?> LockOpenSessionAsync(Guid companyId, CancellationToken ct = default);

    /// <summary>Throws ConflictException when the company already has an open session.</summary>
    Task AddSessionAsync(CashRegisterSession session, CancellationToken ct = default);

    /// <summary>Inserts the movement and saves the pending changes of its session.</summary>
    Task AddMovementAsync(CashRegisterMovement movement, CancellationToken ct = default);
}
