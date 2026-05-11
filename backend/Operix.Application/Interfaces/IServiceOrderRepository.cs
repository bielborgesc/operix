using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface IServiceOrderRepository
{
    Task<(List<ServiceOrder> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, ServiceOrderStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default);
    Task<ServiceOrder?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task<int> CountByCompanyAsync(Guid companyId, CancellationToken ct = default);
    Task<int> CountOpenAsync(Guid companyId, CancellationToken ct = default);
    Task<int> CountCompletedInRangeAsync(Guid companyId, DateTime from, DateTime to, CancellationToken ct = default);
    Task<List<ServiceOrder>> GetRecentAsync(Guid companyId, int count, CancellationToken ct = default);
    Task AddAsync(ServiceOrder order, CancellationToken ct = default);
    Task UpdateAsync(ServiceOrder order, CancellationToken ct = default);
    Task UpdateStatusAsync(Guid orderId, ServiceOrderStatus status, DateTime updatedAt, DateTime? closedAt, ServiceOrderStatusHistory history, CancellationToken ct = default);
    Task DeleteAsync(ServiceOrder order, CancellationToken ct = default);
}
