using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class QuoteRepository(AppDbContext db) : IQuoteRepository
{
    public async Task<(List<Quote> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, QuoteStatus? status,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Quotes.AsNoTracking().Where(q => q.CompanyId == companyId);

        if (status.HasValue)
            query = query.Where(q => q.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(q =>
                EF.Functions.ILike(q.Number, pattern, SearchPattern.Escape) ||
                EF.Functions.ILike(EF.Functions.Unaccent(q.Client.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape) ||
                EF.Functions.ILike(EF.Functions.Unaccent(q.Description), EF.Functions.Unaccent(pattern), SearchPattern.Escape));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(q => q.Client)
            .Include(q => q.Responsible)
            .Include(q => q.Items)
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsSplitQuery()
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Quote?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.Quotes
            .AsNoTracking()
            .Include(q => q.Company)
            .Include(q => q.Client)
            .Include(q => q.Responsible)
            .Include(q => q.Items)
            .AsSplitQuery()
            .FirstOrDefaultAsync(q => q.Id == id && q.CompanyId == companyId, ct);

    public async Task AddAsync(Quote quote, CancellationToken ct = default)
    {
        await db.Quotes.AddAsync(quote, ct);
        await db.SaveChangesAsync(ct);
    }

    // Callers run this inside a unit of work: the statements below only make sense together.
    public async Task UpdateAsync(Quote quote, CancellationToken ct = default)
    {
        await db.Quotes
            .Where(q => q.Id == quote.Id && q.CompanyId == quote.CompanyId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.Description, quote.Description)
                .SetProperty(q => q.ClientNotes, quote.ClientNotes)
                .SetProperty(q => q.InternalNotes, quote.InternalNotes)
                .SetProperty(q => q.Discount, quote.Discount)
                .SetProperty(q => q.DiscountType, quote.DiscountType)
                .SetProperty(q => q.ValidUntil, quote.ValidUntil)
                .SetProperty(q => q.PaymentType, quote.PaymentType)
                .SetProperty(q => q.InstallmentCount, quote.InstallmentCount)
                .SetProperty(q => q.UpdatedAt, quote.UpdatedAt), ct);

        await db.QuoteItems.Where(i => i.QuoteId == quote.Id).ExecuteDeleteAsync(ct);

        // Added explicitly: new items with preset keys would otherwise be treated as updates.
        await db.QuoteItems.AddRangeAsync(quote.Items, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> TryUpdateStatusAsync(Quote quote, QuoteStatus expectedStatus, CancellationToken ct = default)
    {
        var updated = await db.Quotes
            .Where(q => q.Id == quote.Id && q.CompanyId == quote.CompanyId && q.Status == expectedStatus)
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.Status, quote.Status)
                .SetProperty(q => q.UpdatedAt, quote.UpdatedAt)
                .SetProperty(q => q.ServiceOrderId, quote.ServiceOrderId), ct);
        return updated > 0;
    }

    public Task DeleteAsync(Quote quote, CancellationToken ct = default) =>
        db.Quotes
            .Where(q => q.Id == quote.Id && q.CompanyId == quote.CompanyId)
            .ExecuteDeleteAsync(ct);
}
