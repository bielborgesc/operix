using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public record SaleFilter(
    Guid CompanyId,
    Guid? SoldByUserId = null,
    string? Search = null,
    SaleStatus? Status = null,
    Guid? SessionId = null);

public interface ISaleRepository
{
    Task<(List<Sale> Items, int TotalCount)> GetPagedAsync(SaleFilter filter, int page, int pageSize, CancellationToken ct = default);
    Task<Sale?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task<Sale?> GetByRequestIdAsync(Guid requestId, Guid companyId, CancellationToken ct = default);
    /// <summary>Inserts the sale with its items and payments.</summary>
    Task AddAsync(Sale sale, CancellationToken ct = default);

    /// <summary>
    /// Saves the cancellation with a conditional UPDATE (only a Completed sale changes), so two
    /// cancellations of the same sale cannot both succeed. Returns false when nothing changed.
    /// </summary>
    Task<bool> TrySaveCancellationAsync(Sale sale, CancellationToken ct = default);
}
