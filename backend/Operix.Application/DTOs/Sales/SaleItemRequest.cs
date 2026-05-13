namespace Operix.Application.DTOs.Sales;

public class SaleItemRequest
{
    public Guid ProductVariantId { get; set; }
    public decimal Quantity { get; set; }
}
