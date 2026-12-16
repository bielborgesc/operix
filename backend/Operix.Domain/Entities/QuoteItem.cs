using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class QuoteItem
{
    public const decimal MaxQuantity = 1_000_000m;

    public Guid Id { get; set; }
    public Guid QuoteId { get; set; }
    public QuoteItemType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Money.Round(Quantity * UnitPrice);

    public Quote Quote { get; set; } = null!;

    public static QuoteItem Create(QuoteItemType type, string description, decimal quantity, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new BusinessException("Descrição do item é obrigatória.");
        if (quantity <= 0)
            throw new BusinessException("Quantidade deve ser maior que zero.");
        if (quantity > MaxQuantity)
            throw new BusinessException("Quantidade excede o limite permitido.");
        Money.EnsureValidAmount(unitPrice, "Preço unitário");

        var item = new QuoteItem
        {
            Id = Guid.NewGuid(),
            Type = type,
            Description = description.Trim(),
            Quantity = quantity,
            UnitPrice = Money.Round(unitPrice)
        };
        Money.EnsureValidAmount(item.Subtotal, "Subtotal do item");
        return item;
    }
}
