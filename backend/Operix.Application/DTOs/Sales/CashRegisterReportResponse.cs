namespace Operix.Application.DTOs.Sales;

public class CashRegisterReportResponse
{
    public decimal TotalSales { get; set; }
    public int SaleCount { get; set; }
    public decimal TotalByCash { get; set; }
    public decimal TotalByCard { get; set; }
    public decimal TotalByPix { get; set; }
    public decimal TotalWithdrawals { get; set; }
    public decimal TotalDeposits { get; set; }
    public decimal ExpectedCashBalance { get; set; }
    public decimal? DeclaredClosingAmount { get; set; }
    public decimal? Difference { get; set; }
}
