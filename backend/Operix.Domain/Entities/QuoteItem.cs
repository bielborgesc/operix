using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class QuoteItem
{
    public Guid Id { get; set; }
    public Guid QuoteId { get; set; }
    public QuoteItemType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;

    public Quote Quote { get; set; } = null!;
}
