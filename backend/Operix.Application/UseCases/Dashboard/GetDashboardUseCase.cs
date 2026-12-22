using Operix.Application.Common;
using Operix.Application.DTOs.Dashboard;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Dashboard;

public class GetDashboardUseCase(
    IServiceOrderRepository orderRepo,
    IFinancialEntryRepository financialRepo)
{
    private const int RecentOrdersCount = 5;
    private const int MinYear = 2000;
    private const int MaxYear = 2100;

    public async Task<DashboardResponse> ExecuteAsync(
        CompanyRequester requester, int? year = null, int? month = null, CancellationToken ct = default)
    {
        var today = DateTime.UtcNow.Date;
        var y = year ?? today.Year;
        var m = month ?? today.Month;
        if (m is < 1 or > 12 || y is < MinYear or > MaxYear)
            throw new BusinessException("Mês ou ano inválido.");

        var monthStart = new DateTime(y, m, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthEnd = monthStart.AddMonths(1);

        // Technicians see only their own orders and no financial data (see docs/requisitos-v1.md).
        var assignedToId = requester.IsTechnician ? requester.UserId : (Guid?)null;

        var openOrders = await orderRepo.CountOpenAsync(requester.CompanyId, assignedToId, ct);
        var completedToday = await orderRepo.CountCompletedInRangeAsync(requester.CompanyId, assignedToId, today, today.AddDays(1), ct);
        var completedThisMonth = await orderRepo.CountCompletedInRangeAsync(requester.CompanyId, assignedToId, monthStart, monthEnd, ct);

        var recentFilter = new ServiceOrderFilter(requester.CompanyId, StartDate: monthStart, EndDate: monthEnd, AssignedToId: assignedToId);
        var (recentItems, _) = await orderRepo.GetPagedAsync(recentFilter, 1, RecentOrdersCount, ct);
        var recentOrders = recentItems
            .Select(o => new RecentOrderDto(o.Id, o.Number, o.Client?.Name ?? "—", o.Status, o.TotalValue, o.CreatedAt))
            .ToList();

        var summary = requester.IsTechnician
            ? new MonthSummary(0, 0, 0, 0)
            : await financialRepo.GetMonthSummaryAsync(requester.CompanyId, monthStart, monthEnd, ct);
        var cashFlow = requester.IsTechnician
            ? []
            : await BuildCashFlowAsync(requester.CompanyId, monthStart, monthEnd, today, ct);

        return new DashboardResponse(
            openOrders,
            completedToday,
            completedThisMonth,
            summary.Receivable,
            summary.Payable,
            summary.Received,
            summary.Paid,
            recentOrders,
            cashFlow,
            summary.Received,
            summary.Paid,
            summary.Received - summary.Paid);
    }

    /// <summary>One point per day: all days of past months, up to today in the current month, none for future months.</summary>
    private async Task<List<CashFlowDayDto>> BuildCashFlowAsync(
        Guid companyId, DateTime monthStart, DateTime monthEnd, DateTime today, CancellationToken ct)
    {
        var lastDay = monthEnd.AddDays(-1) < today ? monthEnd.AddDays(-1) : today;
        if (lastDay < monthStart)
            return [];

        var byDay = (await financialRepo.GetCashFlowAsync(companyId, monthStart, monthEnd, ct))
            .ToDictionary(d => d.Day.Date);

        return Enumerable.Range(0, (lastDay - monthStart).Days + 1)
            .Select(offset => monthStart.AddDays(offset))
            .Select(day => byDay.TryGetValue(day, out var flow)
                ? new CashFlowDayDto(day, flow.Income, flow.Expenses)
                : new CashFlowDayDto(day, 0, 0))
            .ToList();
    }
}
