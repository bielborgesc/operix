using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ServiceOrderRepository(AppDbContext db) : IServiceOrderRepository
{
    public async Task<(List<ServiceOrder> Items, int TotalCount)> GetPagedAsync(
        ServiceOrderFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.ServiceOrders.AsNoTracking().Where(o => o.CompanyId == filter.CompanyId);

        if (filter.AssignedToId.HasValue)
            query = query.Where(o => o.AssignedToId == filter.AssignedToId.Value);
        if (filter.Status.HasValue)
            query = query.Where(o => o.Status == filter.Status.Value);
        if (filter.ClientId.HasValue)
            query = query.Where(o => o.ClientId == filter.ClientId.Value);
        if (filter.StartDate.HasValue)
            query = query.Where(o => o.CreatedAt >= filter.StartDate.Value);
        if (filter.EndDate.HasValue)
            query = query.Where(o => o.CreatedAt < filter.EndDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = SearchPattern.Contains(filter.Search);
            query = query.Where(o =>
                EF.Functions.ILike(o.Number, pattern, SearchPattern.Escape) ||
                EF.Functions.ILike(EF.Functions.Unaccent(o.Client.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape) ||
                EF.Functions.ILike(EF.Functions.Unaccent(o.Description), EF.Functions.Unaccent(pattern), SearchPattern.Escape));
        }

        var total = await query.CountAsync(ct);
        var items = await WithDetails(query)
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsSplitQuery()
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<ServiceOrder?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        WithDetails(db.ServiceOrders.AsNoTracking())
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id && o.CompanyId == companyId, ct);

    public Task<int> CountOpenAsync(Guid companyId, Guid? assignedToId, CancellationToken ct = default) =>
        ByCompany(companyId, assignedToId).CountAsync(o =>
            o.Status != ServiceOrderStatus.Completed &&
            o.Status != ServiceOrderStatus.Cancelled, ct);

    public Task<int> CountCompletedInRangeAsync(Guid companyId, Guid? assignedToId, DateTime from, DateTime to, CancellationToken ct = default) =>
        ByCompany(companyId, assignedToId).CountAsync(o =>
            o.Status == ServiceOrderStatus.Completed &&
            o.ClosedAt >= from && o.ClosedAt < to, ct);

    public async Task AddAsync(ServiceOrder order, CancellationToken ct = default)
    {
        await db.ServiceOrders.AddAsync(order, ct);
        await db.SaveChangesAsync(ct);
    }

    // Callers run this inside a unit of work: the statements below only make sense together.
    public async Task UpdateAsync(ServiceOrder order, CancellationToken ct = default)
    {
        await db.ServiceOrders
            .Where(o => o.Id == order.Id && o.CompanyId == order.CompanyId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.AssignedToId, order.AssignedToId)
                .SetProperty(o => o.Description, order.Description)
                .SetProperty(o => o.InternalNotes, order.InternalNotes)
                .SetProperty(o => o.ExpectedDate, order.ExpectedDate)
                .SetProperty(o => o.TotalValue, order.TotalValue)
                .SetProperty(o => o.UpdatedAt, order.UpdatedAt), ct);

        await db.ServiceOrderServices.Where(s => s.ServiceOrderId == order.Id).ExecuteDeleteAsync(ct);
        await db.ServiceOrderParts.Where(p => p.ServiceOrderId == order.Id).ExecuteDeleteAsync(ct);

        // Added explicitly: new children with preset keys would otherwise be treated as updates.
        await db.ServiceOrderServices.AddRangeAsync(order.Services, ct);
        await db.ServiceOrderParts.AddRangeAsync(order.Parts, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> TryUpdateStatusAsync(
        ServiceOrder order, ServiceOrderStatus expectedStatus, ServiceOrderStatusHistory history, CancellationToken ct = default)
    {
        var updated = await db.ServiceOrders
            .Where(o => o.Id == order.Id && o.CompanyId == order.CompanyId && o.Status == expectedStatus)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, order.Status)
                .SetProperty(o => o.UpdatedAt, order.UpdatedAt)
                .SetProperty(o => o.ClosedAt, order.ClosedAt), ct);
        if (updated == 0)
            return false;

        await db.ServiceOrderStatusHistories.AddAsync(history, ct);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task DeleteAsync(ServiceOrder order, CancellationToken ct = default) =>
        db.ServiceOrders
            .Where(o => o.Id == order.Id && o.CompanyId == order.CompanyId)
            .ExecuteDeleteAsync(ct);

    private IQueryable<ServiceOrder> ByCompany(Guid companyId, Guid? assignedToId) =>
        db.ServiceOrders.Where(o => o.CompanyId == companyId && (assignedToId == null || o.AssignedToId == assignedToId));

    private static IQueryable<ServiceOrder> WithDetails(IQueryable<ServiceOrder> query) => query
        .Include(o => o.Client)
        .Include(o => o.AssignedTo)
        .Include(o => o.Services)
        .Include(o => o.Parts)
        .Include(o => o.StatusHistory).ThenInclude(h => h.ChangedBy);
}
