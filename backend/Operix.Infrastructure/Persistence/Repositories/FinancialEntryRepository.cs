using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class FinancialEntryRepository(AppDbContext db) : IFinancialEntryRepository
{
    public async Task<(List<FinancialEntry> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, FinancialEntryType? type, FinancialEntryStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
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
        if (startDate.HasValue)
            query = query.Where(e => e.DueDate >= startDate.Value);
        if (endDate.HasValue)
            query = query.Where(e => e.DueDate < endDate.Value);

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

    public async Task<(decimal Receivable, decimal Payable, decimal Received, decimal Paid)> GetMonthSummaryAsync(
        Guid companyId, DateTime monthStart, DateTime monthEnd, CancellationToken ct = default)
    {
        var entries = await db.FinancialEntries
            .Where(e => e.CompanyId == companyId)
            .Select(e => new { e.Type, e.Status, e.Amount, e.PaidAmount, e.DueDate, e.PaidAt })
            .ToListAsync(ct);

        var dueThisMonth = entries.Where(e => e.DueDate >= monthStart && e.DueDate < monthEnd).ToList();
        var paidThisMonth = entries.Where(e => e.PaidAt.HasValue && e.PaidAt.Value >= monthStart && e.PaidAt.Value < monthEnd).ToList();

        // PartiallyPaid entries are excluded from "open" totals: their remaining balance
        // is already tracked as a new Open entry, so including them would double-count.
        var receivable = dueThisMonth
            .Where(e => e.Type == FinancialEntryType.Receivable
                     && e.Status != FinancialEntryStatus.Paid
                     && e.Status != FinancialEntryStatus.PartiallyPaid)
            .Sum(e => e.Amount);
        var payable = dueThisMonth
            .Where(e => e.Type == FinancialEntryType.Payable
                     && e.Status != FinancialEntryStatus.Paid
                     && e.Status != FinancialEntryStatus.PartiallyPaid)
            .Sum(e => e.Amount);
        // For PartiallyPaid entries only the PaidAmount was actually received.
        var received = paidThisMonth
            .Where(e => e.Type == FinancialEntryType.Receivable)
            .Sum(e => e.Status == FinancialEntryStatus.PartiallyPaid ? (e.PaidAmount ?? 0m) : e.Amount);
        var paid = paidThisMonth
            .Where(e => e.Type == FinancialEntryType.Payable)
            .Sum(e => e.Status == FinancialEntryStatus.PartiallyPaid ? (e.PaidAmount ?? 0m) : e.Amount);

        return (receivable, payable, received, paid);
    }

    public Task<FinancialEntry?> GetBySaleIdAsync(Guid saleId, CancellationToken ct = default) =>
        db.FinancialEntries.FirstOrDefaultAsync(e => e.SaleId == saleId, ct);

    public async Task UpdateOverdueAsync(CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        await db.FinancialEntries
            .Where(e => (e.Status == FinancialEntryStatus.Open || e.Status == FinancialEntryStatus.PartiallyPaid)
                        && e.DueDate < today)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, FinancialEntryStatus.Overdue), ct);
    }
}
