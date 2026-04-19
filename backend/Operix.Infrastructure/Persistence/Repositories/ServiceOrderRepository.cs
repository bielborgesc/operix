using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ServiceOrderRepository(AppDbContext db) : IServiceOrderRepository
{
    public async Task<(List<ServiceOrder> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, ServiceOrderStatus? status, Guid? clientId,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.ServiceOrders
            .Include(o => o.Client)
            .Include(o => o.AssignedTo)
            .Include(o => o.Services)
            .Include(o => o.Parts)
            .Include(o => o.StatusHistory).ThenInclude(h => h.ChangedBy)
            .Where(o => o.CompanyId == companyId);

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (clientId.HasValue)
            query = query.Where(o => o.ClientId == clientId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLower();
            query = query.Where(o =>
                o.Number.ToLower().Contains(lower) ||
                o.Client.Name.ToLower().Contains(lower) ||
                o.Description.ToLower().Contains(lower));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<ServiceOrder?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.ServiceOrders
            .Include(o => o.Client)
            .Include(o => o.AssignedTo)
            .Include(o => o.Services)
            .Include(o => o.Parts)
            .Include(o => o.StatusHistory).ThenInclude(h => h.ChangedBy)
            .FirstOrDefaultAsync(o => o.Id == id && o.CompanyId == companyId, ct);

    public Task<int> CountByCompanyAsync(Guid companyId, CancellationToken ct = default) =>
        db.ServiceOrders.CountAsync(o => o.CompanyId == companyId, ct);

    public async Task AddAsync(ServiceOrder order, CancellationToken ct = default)
    {
        await db.ServiceOrders.AddAsync(order, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ServiceOrder order, CancellationToken ct = default)
    {
        db.ServiceOrders.Update(order);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(ServiceOrder order, CancellationToken ct = default)
    {
        db.ServiceOrders.Remove(order);
        await db.SaveChangesAsync(ct);
    }
}
