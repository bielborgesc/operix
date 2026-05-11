using Operix.Application.DTOs.Dashboard;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Dashboard;

public class GetDashboardUseCase(
    IServiceOrderRepository orderRepo,
    IFinancialEntryRepository financialRepo)
{
    public async Task<DashboardResponse> ExecuteAsync(Guid companyId, Guid userId, bool isTechnician, CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var tomorrow = today.AddDays(1);

        var openOrders = await orderRepo.CountOpenAsync(companyId, ct);
        var completedToday = await orderRepo.CountCompletedInRangeAsync(companyId, today, tomorrow, ct);
        var completedThisMonth = await orderRepo.CountCompletedInRangeAsync(companyId, monthStart, monthEnd, ct);
        var recentOrdersList = await orderRepo.GetRecentAsync(companyId, 5, ct);
        var (receivable, payable, received, paid) = await financialRepo.GetMonthSummaryAsync(companyId, monthStart, monthEnd, ct);
        var (allEntries, _) = await financialRepo.GetPagedAsync(companyId, null, null, null, null, null, 1, 10000, ct);

        var recentOrders = recentOrdersList
            .Select(o => new RecentOrderDto(o.Id, o.Number, o.Client?.Name ?? "—", o.Status, o.TotalValue, o.CreatedAt))
            .ToList();

        var paidEntries = allEntries.Where(e => e.PaidAt.HasValue && e.PaidAt.Value >= monthStart && e.PaidAt.Value < monthEnd).ToList();

        var cashFlowDays = Enumerable.Range(0, (today - monthStart).Days + 1)
            .Select(i => monthStart.AddDays(i))
            .Select(day => new CashFlowDayDto(
                day,
                paidEntries.Where(e => e.Type == FinancialEntryType.Receivable && e.PaidAt?.Date == day).Sum(e => e.Amount),
                paidEntries.Where(e => e.Type == FinancialEntryType.Payable && e.PaidAt?.Date == day).Sum(e => e.Amount)))
            .ToList();

        return new DashboardResponse(
            openOrders,
            completedToday,
            completedThisMonth,
            receivable,
            payable,
            received,
            paid,
            recentOrders,
            cashFlowDays,
            received,
            paid,
            received - paid);
    }
}
