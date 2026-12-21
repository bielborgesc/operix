using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class SaleRepository(AppDbContext db) : ISaleRepository
{
    public async Task<(List<Sale> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, int page, int pageSize, string? search,
        SaleStatus? status, Guid? sessionId, CancellationToken ct = default)
    {
        var query = db.Sales
            .Include(s => s.Client)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .Where(s => s.CompanyId == companyId);

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        if (sessionId.HasValue)
            query = query.Where(s => s.CashRegisterSessionId == sessionId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLower();
            query = query.Where(s =>
                s.Number.ToLower().Contains(lower) ||
                (s.Client != null && s.Client.Name.ToLower().Contains(lower)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Sale?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.Sales
            .Include(s => s.Client)
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == id && s.CompanyId == companyId, ct);

    public async Task AddAsync(Sale sale, CancellationToken ct = default)
    {
        await db.Sales.AddAsync(sale, ct);
        // Note: SaveChangesAsync is called by the caller (UnitOfWork) when inside a transaction.
        // For standalone calls (outside transactions), caller must invoke UoW.SaveChangesAsync.
    }

    public async Task UpdateAsync(Sale sale, CancellationToken ct = default)
    {
        db.Sales.Update(sale);
        await db.SaveChangesAsync(ct);
    }

    public async Task<string> GetNextNumberAsync(Guid companyId, CancellationToken ct = default)
    {
        // Serialize number generation per company: the advisory lock is held until the
        // surrounding transaction commits/rolls back, so two concurrent sales cannot
        // read the same "last number" (RN-PDV-010).
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({companyId.ToString()}, 0))", ct);

        // Extract the numeric suffix from existing numbers like "VD-0001".
        // Ordering by length first keeps the comparison numeric once the
        // sequence grows past the 4-digit padding ("VD-10000" > "VD-9999").
        var lastNumber = await db.Sales
            .Where(s => s.CompanyId == companyId)
            .Select(s => s.Number)
            .OrderByDescending(n => n.Length)
            .ThenByDescending(n => n)
            .FirstOrDefaultAsync(ct);

        int next = 1;
        if (lastNumber != null && lastNumber.StartsWith("VD-") && int.TryParse(lastNumber[3..], out var parsed))
            next = parsed + 1;

        return $"VD-{next:D4}";
    }
}
