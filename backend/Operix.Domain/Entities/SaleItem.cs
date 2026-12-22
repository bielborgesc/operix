namespace Operix.Domain.Entities;

public class SaleItem
{
    public Guid Id { get; set; }
    public Guid SaleId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;  // snapshot
    public string? VariantDescription { get; set; }           // snapshot
    public decimal Quantity { get; set; }                     // min 0.001
    public decimal UnitPrice { get; set; }                    // snapshot
    public decimal Subtotal { get; set; }                     // Quantity × UnitPrice

    public string DisplayName => VariantDescription is null ? ProductName : $"{ProductName} ({VariantDescription})";

    public Sale Sale { get; set; } = null!;
    public ProductVariant ProductVariant { get; set; } = null!;
}
