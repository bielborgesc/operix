using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Dashboard;

public record DashboardResponse(
    int OpenOrders,
    int CompletedTodayOrders,
    int CompletedThisMonthOrders,
    decimal ReceivableThisMonth,
    decimal PayableThisMonth,
    decimal ReceivedThisMonth,
    decimal PaidThisMonth,
    List<RecentOrderDto> RecentOrders,
    List<CashFlowDayDto> CashFlow,
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal Balance
);

public record RecentOrderDto(
    Guid Id,
    string Number,
    string ClientName,
    ServiceOrderStatus Status,
    decimal TotalValue,
    DateTime CreatedAt
);

public record CashFlowDayDto(
    DateTime Date,
    decimal Income,
    decimal Expenses
);
