using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface IQuoteRepository
{
    Task<(List<Quote> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, QuoteStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<Quote?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(Quote quote, CancellationToken ct = default);

    /// <summary>Saves the editable fields and replaces the items.</summary>
    Task UpdateAsync(Quote quote, CancellationToken ct = default);

    /// <summary>
    /// Saves status, update date and linked service order only if the stored status is still
    /// <paramref name="expectedStatus"/>. Returns false when another request changed the quote first.
    /// </summary>
    Task<bool> TryUpdateStatusAsync(Quote quote, QuoteStatus expectedStatus, CancellationToken ct = default);

    Task DeleteAsync(Quote quote, CancellationToken ct = default);
}
