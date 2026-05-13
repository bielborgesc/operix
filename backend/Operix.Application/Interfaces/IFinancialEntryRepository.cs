using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface IFinancialEntryRepository
{
    Task<(List<FinancialEntry> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, FinancialEntryType? type, FinancialEntryStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default);
    Task<FinancialEntry?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(FinancialEntry entry, CancellationToken ct = default);
    Task UpdateAsync(FinancialEntry entry, CancellationToken ct = default);
    Task DeleteAsync(FinancialEntry entry, CancellationToken ct = default);
    Task UpdateOverdueAsync(CancellationToken ct = default);
    Task<(decimal Receivable, decimal Payable, decimal Received, decimal Paid)> GetMonthSummaryAsync(Guid companyId, DateTime monthStart, DateTime monthEnd, CancellationToken ct = default);
    Task<FinancialEntry?> GetBySaleIdAsync(Guid saleId, CancellationToken ct = default);
}
