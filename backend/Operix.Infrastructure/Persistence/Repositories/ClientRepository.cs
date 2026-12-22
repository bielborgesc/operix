using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ClientRepository(AppDbContext db) : IClientRepository
{
    public async Task<(List<Client> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Clients.AsNoTracking().Where(c => c.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(c =>
                EF.Functions.ILike(EF.Functions.Unaccent(c.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape) ||
                (c.Phone != null && EF.Functions.ILike(c.Phone, pattern, SearchPattern.Escape)) ||
                (c.Document != null && EF.Functions.ILike(c.Document, pattern, SearchPattern.Escape)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(List<Client> Items, int TotalCount)> GetPagedForAssigneeAsync(
        Guid companyId, Guid assigneeId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Clients.AsNoTracking().Where(c => c.CompanyId == companyId &&
            db.ServiceOrders.Any(o => o.ClientId == c.Id && o.CompanyId == companyId && o.AssignedToId == assigneeId));

        // Only the fields a technician can see are searchable, so a search cannot reveal a document number.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(c =>
                EF.Functions.ILike(EF.Functions.Unaccent(c.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape) ||
                (c.Phone != null && EF.Functions.ILike(c.Phone, pattern, SearchPattern.Escape)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<bool> IsClientOfAssigneeAsync(Guid clientId, Guid companyId, Guid assigneeId, CancellationToken ct = default) =>
        db.ServiceOrders.AnyAsync(o => o.ClientId == clientId && o.CompanyId == companyId && o.AssignedToId == assigneeId, ct);

    public Task<Client?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Id == id && c.CompanyId == companyId, ct);

    public async Task<bool> HasLinkedRecordsAsync(Guid clientId, Guid companyId, CancellationToken ct = default) =>
        await db.ServiceOrders.AnyAsync(o => o.ClientId == clientId && o.CompanyId == companyId, ct)
        || await db.Quotes.AnyAsync(q => q.ClientId == clientId && q.CompanyId == companyId, ct)
        || await db.FinancialEntries.AnyAsync(f => f.ClientId == clientId && f.CompanyId == companyId, ct)
        || await db.Sales.AnyAsync(s => s.ClientId == clientId && s.CompanyId == companyId, ct);

    public async Task AddAsync(Client client, CancellationToken ct = default)
    {
        await db.Clients.AddAsync(client, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Client client, CancellationToken ct = default)
    {
        db.Clients.Update(client);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Client client, CancellationToken ct = default)
    {
        db.Clients.Remove(client);
        await db.SaveChangesAsync(ct);
    }
}
