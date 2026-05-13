using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class CashRegisterRepository(AppDbContext db) : ICashRegisterRepository
{
    public Task<CashRegisterSession?> GetOpenSessionAsync(Guid companyId, CancellationToken ct = default) =>
        db.CashRegisterSessions
            .Include(s => s.Movements)
            .Include(s => s.Sales)
                .ThenInclude(s => s.Payments)
            .FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Status == CashRegisterStatus.Open, ct);

    public Task<CashRegisterSession?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.CashRegisterSessions
            .Include(s => s.Movements)
            .Include(s => s.Sales)
                .ThenInclude(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == id && s.CompanyId == companyId, ct);

    public async Task AddSessionAsync(CashRegisterSession session, CancellationToken ct = default)
    {
        await db.CashRegisterSessions.AddAsync(session, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateSessionAsync(CashRegisterSession session, CancellationToken ct = default)
    {
        db.CashRegisterSessions.Update(session);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddMovementAsync(CashRegisterMovement movement, CancellationToken ct = default)
    {
        await db.CashRegisterMovements.AddAsync(movement, ct);
        await db.SaveChangesAsync(ct);
    }
}
