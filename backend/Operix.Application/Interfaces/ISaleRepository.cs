using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface ISaleRepository
{
    Task<(List<Sale> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, int page, int pageSize, string? search,
        SaleStatus? status, Guid? sessionId, CancellationToken ct = default);
    Task<Sale?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(Sale sale, CancellationToken ct = default);
    Task UpdateAsync(Sale sale, CancellationToken ct = default);
    Task<string> GetNextNumberAsync(Guid companyId, CancellationToken ct = default);
}
