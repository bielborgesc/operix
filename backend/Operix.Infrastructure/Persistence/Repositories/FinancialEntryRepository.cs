using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class FinancialEntryRepository(AppDbContext db) : IFinancialEntryRepository
{
    public async Task<(List<FinancialEntry> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, FinancialEntryType? type, FinancialEntryStatus? status, Guid? clientId,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.FinancialEntries
            .Include(e => e.Client)
            .Where(e => e.CompanyId == companyId);

        if (type.HasValue)
            query = query.Where(e => e.Type == type.Value);
        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);
        if (clientId.HasValue)
            query = query.Where(e => e.ClientId == clientId.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(e => e.DueDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<FinancialEntry?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.FinancialEntries.Include(e => e.Client)
            .FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == companyId, ct);

    public async Task AddAsync(FinancialEntry entry, CancellationToken ct = default)
    {
        await db.FinancialEntries.AddAsync(entry, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(FinancialEntry entry, CancellationToken ct = default)
    {
        db.FinancialEntries.Update(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(FinancialEntry entry, CancellationToken ct = default)
    {
        db.FinancialEntries.Remove(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateOverdueAsync(CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        await db.FinancialEntries
            .Where(e => e.Status == FinancialEntryStatus.Open && e.DueDate < today)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, FinancialEntryStatus.Overdue), ct);
    }
}
