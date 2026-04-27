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
        var query = db.Quotes
            .Include(q => q.Client)
            .Include(q => q.Responsible)
            .Include(q => q.Items)
            .Where(q => q.CompanyId == companyId);

        if (status.HasValue)
            query = query.Where(q => q.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLower();
            query = query.Where(q =>
                q.Number.ToLower().Contains(lower) ||
                q.Client.Name.ToLower().Contains(lower) ||
                q.Description.ToLower().Contains(lower));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(q => q.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Quote?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.Quotes
            .Include(q => q.Company)
            .Include(q => q.Client)
            .Include(q => q.Responsible)
            .Include(q => q.Items)
            .FirstOrDefaultAsync(q => q.Id == id && q.CompanyId == companyId, ct);

    public Task<int> CountByCompanyAsync(Guid companyId, CancellationToken ct = default) =>
        db.Quotes.CountAsync(q => q.CompanyId == companyId, ct);

    public async Task AddAsync(Quote quote, CancellationToken ct = default)
    {
        await db.Quotes.AddAsync(quote, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Quote quote, CancellationToken ct = default)
    {
        db.Entry(quote).State = EntityState.Modified;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Quote quote, CancellationToken ct = default)
    {
        db.Quotes.Remove(quote);
        await db.SaveChangesAsync(ct);
    }
}
