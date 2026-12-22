namespace Operix.Application.DTOs.Sales;

public class CashRegisterSessionResponse
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public decimal OpeningAmount { get; set; }
    public decimal? ClosingAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public List<CashRegisterMovementResponse> Movements { get; set; } = [];
    // Null (and Movements empty) for technicians: the company's takings are management information.
    public decimal? TotalSales { get; set; }
    public int? SaleCount { get; set; }
}
