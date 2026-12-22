using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class SaleRepository(AppDbContext db) : ISaleRepository
{
    private IQueryable<Sale> SalesWithDetails => db.Sales
        .Include(s => s.Client)
        .Include(s => s.Items)
        .Include(s => s.Payments)
        .AsSplitQuery();

    public async Task<(List<Sale> Items, int TotalCount)> GetPagedAsync(
        SaleFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = SalesWithDetails.AsNoTracking().Where(s => s.CompanyId == filter.CompanyId);

        if (filter.SoldByUserId.HasValue)
            query = query.Where(s => s.SoldByUserId == filter.SoldByUserId.Value);
        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);
        if (filter.SessionId.HasValue)
            query = query.Where(s => s.CashRegisterSessionId == filter.SessionId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = SearchPattern.Contains(filter.Search);
            query = query.Where(s =>
                EF.Functions.ILike(s.Number, pattern, SearchPattern.Escape) ||
                (s.Client != null &&
                 EF.Functions.ILike(EF.Functions.Unaccent(s.Client.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .ThenByDescending(s => s.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Sale?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        SalesWithDetails.FirstOrDefaultAsync(s => s.Id == id && s.CompanyId == companyId, ct);

    public Task<Sale?> GetByRequestIdAsync(Guid requestId, Guid companyId, CancellationToken ct = default) =>
        db.Sales.AsNoTracking().FirstOrDefaultAsync(s => s.RequestId == requestId && s.CompanyId == companyId, ct);

    public async Task AddAsync(Sale sale, CancellationToken ct = default)
    {
        db.Sales.Add(sale);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> TrySaveCancellationAsync(Sale sale, CancellationToken ct = default)
    {
        var updated = await db.Sales
            .Where(s => s.Id == sale.Id && s.CompanyId == sale.CompanyId && s.Status == SaleStatus.Completed)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SaleStatus.Cancelled), ct);

        // Already written above; keeps a later SaveChanges from writing it again.
        db.Entry(sale).Property(s => s.Status).IsModified = false;
        return updated == 1;
    }
}
