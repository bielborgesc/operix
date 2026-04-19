using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ClientRepository(AppDbContext db) : IClientRepository
{
    public async Task<(List<Client> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Clients.Where(c => c.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(lower) ||
                (c.Phone != null && c.Phone.Contains(lower)) ||
                (c.Document != null && c.Document.Contains(lower)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Client?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Id == id && c.CompanyId == companyId, ct);

    public async Task<bool> HasActiveServiceOrdersAsync(Guid clientId, CancellationToken ct = default) =>
        await db.ServiceOrders.AnyAsync(so =>
            so.ClientId == clientId &&
            so.Status != ServiceOrderStatus.Completed &&
            so.Status != ServiceOrderStatus.Cancelled, ct);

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
