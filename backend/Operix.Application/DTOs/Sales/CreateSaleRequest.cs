namespace Operix.Application.DTOs.Sales;

public class CreateSaleRequest
{
    public Guid? ClientId { get; set; }
    public List<SaleItemRequest> Items { get; set; } = [];
    public List<SalePaymentRequest> Payments { get; set; } = [];
    public decimal DiscountAmount { get; set; } = 0;
}
