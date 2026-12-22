namespace Operix.Application.DTOs.Sales;

public class SaleResponse
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid? ClientId { get; set; }
    public string? ClientName { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public Guid SoldByUserId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SaleItemResponse> Items { get; set; } = [];
    public List<SalePaymentResponse> Payments { get; set; } = [];
}
