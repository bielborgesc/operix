namespace Operix.Domain.Entities;

public class ProductVariant
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string? SKU { get; set; }
    public decimal? PriceOverride { get; set; }
    public decimal StockQuantity { get; set; } = 0;
    public decimal MinStockAlert { get; set; } = 0;
    public bool IsActive { get; set; } = true;

    public Product Product { get; set; } = null!;
    public ICollection<ProductVariantAttributeValue> AttributeValues { get; set; } = [];
    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
