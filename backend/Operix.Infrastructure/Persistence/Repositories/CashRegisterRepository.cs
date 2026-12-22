using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Infrastructure.Persistence.Repositories;

public class CashRegisterRepository(AppDbContext db) : ICashRegisterRepository
{
    private IQueryable<CashRegisterSession> SessionsWithDetails => db.CashRegisterSessions
        .Include(s => s.Movements)
        .Include(s => s.Sales)
            .ThenInclude(s => s.Payments)
        .AsSplitQuery();

    public Task<CashRegisterSession?> GetOpenSessionAsync(Guid companyId, CancellationToken ct = default) =>
        SessionsWithDetails.FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Status == CashRegisterStatus.Open, ct);

    public Task<CashRegisterSession?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        SessionsWithDetails.FirstOrDefaultAsync(s => s.Id == id && s.CompanyId == companyId, ct);

    public async Task<Guid?> LockOpenSessionAsync(Guid companyId, CancellationToken ct = default)
    {
        var ids = await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value" FROM "CashRegisterSessions"
            WHERE "CompanyId" = {companyId} AND "Status" = {(int)CashRegisterStatus.Open}
            FOR UPDATE
            """).ToListAsync(ct);
        return ids.Count == 0 ? null : ids[0];
    }

    public async Task AddSessionAsync(CashRegisterSession session, CancellationToken ct = default)
    {
        db.CashRegisterSessions.Add(session);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex))
        {
            // Another request opened the register first (unique index on the open session).
            db.ChangeTracker.Clear();
            throw new ConflictException(CashRegisterSession.AlreadyOpenMessage);
        }
    }

    public async Task AddMovementAsync(CashRegisterMovement movement, CancellationToken ct = default)
    {
        // Added explicitly: found through the tracked session, a new child with its key set
        // would be treated as an existing row and updated instead of inserted.
        db.CashRegisterMovements.Add(movement);
        await db.SaveChangesAsync(ct);
    }
}
