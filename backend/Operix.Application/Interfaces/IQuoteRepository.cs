using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface IQuoteRepository
{
    Task<(List<Quote> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, QuoteStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<Quote?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task<int> CountByCompanyAsync(Guid companyId, CancellationToken ct = default);
    Task AddAsync(Quote quote, CancellationToken ct = default);
    Task UpdateAsync(Quote quote, CancellationToken ct = default);
    Task DeleteAsync(Quote quote, CancellationToken ct = default);
}
