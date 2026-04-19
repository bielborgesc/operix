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

        var (allOrders, _) = await orderRepo.GetPagedAsync(companyId, null, null, null, 1, 1000, ct);

        var visibleOrders = isTechnician
            ? allOrders.Where(o => o.AssignedToId == userId).ToList()
            : allOrders;

        var openOrders = visibleOrders.Count(o => o.Status != ServiceOrderStatus.Completed && o.Status != ServiceOrderStatus.Cancelled);
        var completedToday = visibleOrders.Count(o => o.Status == ServiceOrderStatus.Completed && o.ClosedAt?.Date == today);

        var (financialEntries, _) = await financialRepo.GetPagedAsync(companyId, null, null, null, 1, 10000, ct);

        var monthlyEntries = financialEntries.Where(e => e.DueDate >= monthStart && e.DueDate < monthEnd).ToList();
        var receivableThisMonth = monthlyEntries.Where(e => e.Type == FinancialEntryType.Receivable && e.Status != FinancialEntryStatus.Paid).Sum(e => e.Amount);
        var payableThisMonth = monthlyEntries.Where(e => e.Type == FinancialEntryType.Payable && e.Status != FinancialEntryStatus.Paid).Sum(e => e.Amount);

        var recentOrders = visibleOrders
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .Select(o => new RecentOrderDto(o.Id, o.Number, o.Client?.Name ?? "—", o.Status, o.TotalValue, o.CreatedAt))
            .ToList();

        var paidEntries = financialEntries.Where(e => e.PaidAt >= monthStart && e.PaidAt < monthEnd).ToList();
        var totalIncome = paidEntries.Where(e => e.Type == FinancialEntryType.Receivable).Sum(e => e.Amount);
        var totalExpenses = paidEntries.Where(e => e.Type == FinancialEntryType.Payable).Sum(e => e.Amount);

        var cashFlowDays = Enumerable.Range(0, (today - monthStart).Days + 1)
            .Select(i => monthStart.AddDays(i))
            .Select(day => new CashFlowDayDto(
                day,
                paidEntries.Where(e => e.Type == FinancialEntryType.Receivable && e.PaidAt?.Date == day).Sum(e => e.Amount),
                paidEntries.Where(e => e.Type == FinancialEntryType.Payable && e.PaidAt?.Date == day).Sum(e => e.Amount)))
            .ToList();

        return new DashboardResponse(
            openOrders, completedToday,
            receivableThisMonth, payableThisMonth,
            recentOrders, cashFlowDays,
            totalIncome, totalExpenses, totalIncome - totalExpenses);
    }
}
