using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class FinancialEntryRepository(AppDbContext db) : IFinancialEntryRepository
{
    public async Task<(List<FinancialEntry> Items, int TotalCount)> GetPagedAsync(
        FinancialEntryFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = Filtered(filter);

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(e => e.Client)
            .OrderByDescending(e => e.DueDate)
            .ThenByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<FinancialTotals> GetTotalsAsync(FinancialEntryFilter filter, CancellationToken ct = default)
    {
        var totals = await Filtered(filter)
            .GroupBy(_ => 1)
            .Select(g => new FinancialTotals(
                g.Sum(e => e.Status == FinancialEntryStatus.Open ? e.Amount : 0m),
                g.Sum(e => e.Status == FinancialEntryStatus.Paid ? e.Amount
                    : e.Status == FinancialEntryStatus.PartiallyPaid ? e.PaidAmount ?? 0m
                    : 0m),
                g.Sum(e => e.Status == FinancialEntryStatus.Overdue ? e.Amount : 0m)))
            .FirstOrDefaultAsync(ct);

        return totals ?? new FinancialTotals(0, 0, 0);
    }

    public Task<FinancialEntry?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.FinancialEntries.AsNoTracking().Include(e => e.Client)
            .FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == companyId, ct);

    public async Task AddAsync(FinancialEntry entry, CancellationToken ct = default)
    {
        await db.FinancialEntries.AddAsync(entry, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddRangeAsync(IEnumerable<FinancialEntry> entries, CancellationToken ct = default)
    {
        await db.FinancialEntries.AddRangeAsync(entries, ct);
        await db.SaveChangesAsync(ct);
    }

    public Task UpdateAsync(FinancialEntry entry, CancellationToken ct = default) =>
        db.FinancialEntries
            .Where(e => e.Id == entry.Id && e.CompanyId == entry.CompanyId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Description, entry.Description)
                .SetProperty(e => e.ClientId, entry.ClientId)
                .SetProperty(e => e.SupplierName, entry.SupplierName)
                .SetProperty(e => e.Amount, entry.Amount)
                .SetProperty(e => e.DueDate, entry.DueDate)
                .SetProperty(e => e.Category, entry.Category)
                .SetProperty(e => e.Notes, entry.Notes)
                .SetProperty(e => e.Status, entry.Status), ct);

    public async Task<bool> TrySavePaymentAsync(FinancialEntry entry, FinancialEntryStatus expectedStatus, CancellationToken ct = default)
    {
        var updated = await db.FinancialEntries
            .Where(e => e.Id == entry.Id && e.CompanyId == entry.CompanyId && e.Status == expectedStatus)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, entry.Status)
                .SetProperty(e => e.PaidAt, entry.PaidAt)
                .SetProperty(e => e.PaidAmount, entry.PaidAmount), ct);
        return updated > 0;
    }

    public Task DeleteAsync(FinancialEntry entry, CancellationToken ct = default) =>
        db.FinancialEntries
            .Where(e => e.Id == entry.Id && e.CompanyId == entry.CompanyId)
            .ExecuteDeleteAsync(ct);

    public async Task<MonthSummary> GetMonthSummaryAsync(
        Guid companyId, DateTime monthStart, DateTime monthEnd, CancellationToken ct = default)
    {
        var byCompany = db.FinancialEntries.Where(e => e.CompanyId == companyId);

        // Partially paid entries are left out of the open totals: their balance is a separate open entry.
        var due = await byCompany
            .Where(e => e.DueDate >= monthStart && e.DueDate < monthEnd
                        && (e.Status == FinancialEntryStatus.Open || e.Status == FinancialEntryStatus.Overdue))
            .GroupBy(e => e.Type)
            .Select(g => new { Type = g.Key, Total = g.Sum(e => e.Amount) })
            .ToListAsync(ct);

        // A cancelled sale keeps its PaidAt for the history, but its money went back.
        var settled = await byCompany
            .Where(e => e.PaidAt >= monthStart && e.PaidAt < monthEnd && e.Status != FinancialEntryStatus.Cancelled)
            .GroupBy(e => e.Type)
            .Select(g => new { Type = g.Key, Total = g.Sum(e => e.Status == FinancialEntryStatus.PartiallyPaid ? e.PaidAmount ?? 0m : e.Amount) })
            .ToListAsync(ct);

        decimal Sum<T>(IEnumerable<T> rows, Func<T, bool> match, Func<T, decimal> total) => rows.Where(match).Sum(total);

        return new MonthSummary(
            Sum(due, r => r.Type == FinancialEntryType.Receivable, r => r.Total),
            Sum(due, r => r.Type == FinancialEntryType.Payable, r => r.Total),
            Sum(settled, r => r.Type == FinancialEntryType.Receivable, r => r.Total),
            Sum(settled, r => r.Type == FinancialEntryType.Payable, r => r.Total));
    }

    public Task<FinancialEntry?> GetBySaleIdAsync(Guid saleId, Guid companyId, CancellationToken ct = default) =>
        db.FinancialEntries.FirstOrDefaultAsync(e => e.SaleId == saleId && e.CompanyId == companyId, ct);

    public async Task<List<CashFlowDay>> GetCashFlowAsync(Guid companyId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var rows = await db.FinancialEntries
            .Where(e => e.CompanyId == companyId && e.PaidAt >= from && e.PaidAt < to && e.Status != FinancialEntryStatus.Cancelled)
            .GroupBy(e => new { Day = e.PaidAt!.Value.Date, e.Type })
            .Select(g => new { g.Key.Day, g.Key.Type, Total = g.Sum(e => e.Status == FinancialEntryStatus.PartiallyPaid ? e.PaidAmount ?? 0m : e.Amount) })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.Day)
            .Select(g => new CashFlowDay(
                g.Key,
                g.Where(r => r.Type == FinancialEntryType.Receivable).Sum(r => r.Total),
                g.Where(r => r.Type == FinancialEntryType.Payable).Sum(r => r.Total)))
            .ToList();
    }

    // Only open entries become overdue: partially paid ones are closed and their balance has its own entry.
    public Task UpdateOverdueAsync(DateTime today, CancellationToken ct = default) =>
        db.FinancialEntries
            .Where(e => e.Status == FinancialEntryStatus.Open && e.DueDate < today)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, FinancialEntryStatus.Overdue), ct);

    private IQueryable<FinancialEntry> Filtered(FinancialEntryFilter filter)
    {
        var query = db.FinancialEntries.AsNoTracking().Where(e => e.CompanyId == filter.CompanyId);

        if (filter.Type.HasValue)
            query = query.Where(e => e.Type == filter.Type.Value);
        if (filter.Status.HasValue)
            query = query.Where(e => e.Status == filter.Status.Value);
        if (filter.ClientId.HasValue)
            query = query.Where(e => e.ClientId == filter.ClientId.Value);
        if (filter.StartDate.HasValue)
            query = query.Where(e => e.DueDate >= filter.StartDate.Value);
        if (filter.EndDate.HasValue)
            query = query.Where(e => e.DueDate < filter.EndDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = SearchPattern.Contains(filter.Search);
            query = query.Where(e =>
                EF.Functions.ILike(EF.Functions.Unaccent(e.Description), EF.Functions.Unaccent(pattern), SearchPattern.Escape) ||
                (e.SupplierName != null && EF.Functions.ILike(EF.Functions.Unaccent(e.SupplierName), EF.Functions.Unaccent(pattern), SearchPattern.Escape)) ||
                (e.Client != null && EF.Functions.ILike(EF.Functions.Unaccent(e.Client.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape)));
        }

        return query;
    }
}
