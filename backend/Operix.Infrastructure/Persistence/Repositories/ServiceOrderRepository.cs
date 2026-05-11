using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ServiceOrderRepository(AppDbContext db) : IServiceOrderRepository
{
    public async Task<(List<ServiceOrder> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, ServiceOrderStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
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

        if (startDate.HasValue)
            query = query.Where(o => o.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.CreatedAt < endDate.Value);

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
            .AsNoTracking()
            .Include(o => o.Client)
            .Include(o => o.AssignedTo)
            .Include(o => o.Services)
            .Include(o => o.Parts)
            .Include(o => o.StatusHistory).ThenInclude(h => h.ChangedBy)
            .FirstOrDefaultAsync(o => o.Id == id && o.CompanyId == companyId, ct);

    public Task<int> CountByCompanyAsync(Guid companyId, CancellationToken ct = default) =>
        db.ServiceOrders.CountAsync(o => o.CompanyId == companyId, ct);

    public Task<int> CountOpenAsync(Guid companyId, CancellationToken ct = default) =>
        db.ServiceOrders.CountAsync(o => o.CompanyId == companyId &&
            o.Status != ServiceOrderStatus.Completed &&
            o.Status != ServiceOrderStatus.Cancelled, ct);

    public Task<int> CountCompletedInRangeAsync(Guid companyId, DateTime from, DateTime to, CancellationToken ct = default) =>
        db.ServiceOrders.CountAsync(o => o.CompanyId == companyId &&
            o.Status == ServiceOrderStatus.Completed &&
            o.ClosedAt.HasValue && o.ClosedAt.Value >= from && o.ClosedAt.Value < to, ct);

    public Task<List<ServiceOrder>> GetRecentAsync(Guid companyId, int count, CancellationToken ct = default) =>
        db.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Client)
            .Where(o => o.CompanyId == companyId)
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .ToListAsync(ct);

    public async Task AddAsync(ServiceOrder order, CancellationToken ct = default)
    {
        await db.ServiceOrders.AddAsync(order, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ServiceOrder order, CancellationToken ct = default)
    {
        await db.ServiceOrders
            .Where(o => o.Id == order.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.AssignedToId, order.AssignedToId)
                .SetProperty(o => o.Description, order.Description)
                .SetProperty(o => o.InternalNotes, order.InternalNotes)
                .SetProperty(o => o.ExpectedDate, order.ExpectedDate)
                .SetProperty(o => o.TotalValue, order.TotalValue)
                .SetProperty(o => o.UpdatedAt, order.UpdatedAt), ct);

        await db.ServiceOrderServices
            .Where(s => s.ServiceOrderId == order.Id)
            .ExecuteDeleteAsync(ct);
        await db.ServiceOrderParts
            .Where(p => p.ServiceOrderId == order.Id)
            .ExecuteDeleteAsync(ct);

        if (order.Services.Count > 0)
            await db.ServiceOrderServices.AddRangeAsync(order.Services, ct);
        if (order.Parts.Count > 0)
            await db.ServiceOrderParts.AddRangeAsync(order.Parts, ct);

        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateStatusAsync(
        Guid orderId, ServiceOrderStatus status, DateTime updatedAt, DateTime? closedAt,
        ServiceOrderStatusHistory history, CancellationToken ct = default)
    {
        await db.ServiceOrders
            .Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, status)
                .SetProperty(o => o.UpdatedAt, updatedAt)
                .SetProperty(o => o.ClosedAt, closedAt), ct);

        await db.ServiceOrderStatusHistories.AddAsync(history, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(ServiceOrder order, CancellationToken ct = default)
    {
        db.ServiceOrders.Remove(order);
        await db.SaveChangesAsync(ct);
    }
}
