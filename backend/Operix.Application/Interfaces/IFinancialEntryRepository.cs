using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public record FinancialEntryFilter(
    Guid CompanyId,
    FinancialEntryType? Type = null,
    FinancialEntryStatus? Status = null,
    Guid? ClientId = null,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    string? Search = null);

public record FinancialTotals(decimal OpenAmount, decimal ReceivedAmount, decimal OverdueAmount);

public record MonthSummary(decimal Receivable, decimal Payable, decimal Received, decimal Paid);

public record CashFlowDay(DateTime Day, decimal Income, decimal Expenses);

public interface IFinancialEntryRepository
{
    Task<(List<FinancialEntry> Items, int TotalCount)> GetPagedAsync(FinancialEntryFilter filter, int page, int pageSize, CancellationToken ct = default);
    Task<FinancialTotals> GetTotalsAsync(FinancialEntryFilter filter, CancellationToken ct = default);
    Task<FinancialEntry?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(FinancialEntry entry, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<FinancialEntry> entries, CancellationToken ct = default);
    Task UpdateAsync(FinancialEntry entry, CancellationToken ct = default);

    /// <summary>
    /// Saves the payment fields only if the stored status is still <paramref name="expectedStatus"/>.
    /// Returns false when another request paid the entry first.
    /// </summary>
    Task<bool> TrySavePaymentAsync(FinancialEntry entry, FinancialEntryStatus expectedStatus, CancellationToken ct = default);

    Task DeleteAsync(FinancialEntry entry, CancellationToken ct = default);
    Task UpdateOverdueAsync(DateTime today, CancellationToken ct = default);
    Task<MonthSummary> GetMonthSummaryAsync(Guid companyId, DateTime monthStart, DateTime monthEnd, CancellationToken ct = default);
    Task<List<CashFlowDay>> GetCashFlowAsync(Guid companyId, DateTime from, DateTime to, CancellationToken ct = default);
    Task<FinancialEntry?> GetBySaleIdAsync(Guid saleId, Guid companyId, CancellationToken ct = default);
}
