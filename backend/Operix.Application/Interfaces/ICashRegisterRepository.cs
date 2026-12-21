using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface ICashRegisterRepository
{
    Task<CashRegisterSession?> GetOpenSessionAsync(Guid companyId, CancellationToken ct = default);
    Task<CashRegisterSession?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddSessionAsync(CashRegisterSession session, CancellationToken ct = default);
    Task UpdateSessionAsync(CashRegisterSession session, CancellationToken ct = default);
    Task AddMovementAsync(CashRegisterMovement movement, CancellationToken ct = default);
}
