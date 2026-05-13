using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class StockMovement
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductVariantId { get; set; }
    public StockMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public string? Reason { get; set; }
    public Guid? SourceSaleId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public ProductVariant ProductVariant { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
}
