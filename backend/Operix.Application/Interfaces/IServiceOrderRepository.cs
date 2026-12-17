using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public record ServiceOrderFilter(
    Guid CompanyId,
    string? Search = null,
    ServiceOrderStatus? Status = null,
    Guid? ClientId = null,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    Guid? AssignedToId = null);

public interface IServiceOrderRepository
{
    Task<(List<ServiceOrder> Items, int TotalCount)> GetPagedAsync(ServiceOrderFilter filter, int page, int pageSize, CancellationToken ct = default);
    Task<ServiceOrder?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task<int> CountOpenAsync(Guid companyId, Guid? assignedToId, CancellationToken ct = default);
    Task<int> CountCompletedInRangeAsync(Guid companyId, Guid? assignedToId, DateTime from, DateTime to, CancellationToken ct = default);
    Task AddAsync(ServiceOrder order, CancellationToken ct = default);

    /// <summary>Saves the editable fields and replaces services and parts.</summary>
    Task UpdateAsync(ServiceOrder order, CancellationToken ct = default);

    /// <summary>
    /// Saves the new status only if the stored status is still <paramref name="expectedStatus"/>.
    /// Returns false when another request changed the order first.
    /// </summary>
    Task<bool> TryUpdateStatusAsync(ServiceOrder order, ServiceOrderStatus expectedStatus, ServiceOrderStatusHistory history, CancellationToken ct = default);

    Task DeleteAsync(ServiceOrder order, CancellationToken ct = default);
}
