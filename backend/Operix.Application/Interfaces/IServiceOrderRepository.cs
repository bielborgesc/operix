using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface IServiceOrderRepository
{
    Task<(List<ServiceOrder> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, ServiceOrderStatus? status, Guid? clientId, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceOrder?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task<int> CountByCompanyAsync(Guid companyId, CancellationToken ct = default);
    Task AddAsync(ServiceOrder order, CancellationToken ct = default);
    Task UpdateAsync(ServiceOrder order, CancellationToken ct = default);
    Task DeleteAsync(ServiceOrder order, CancellationToken ct = default);
}
