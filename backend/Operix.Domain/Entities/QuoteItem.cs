using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class QuoteItem
{
    public const decimal MaxQuantity = 1_000_000m;
    // Matches the numeric(18,4) column, so the stored quantity is exactly the one used in the totals.
    private const int QuantityDecimals = 4;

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
        if (quantity != Math.Round(quantity, QuantityDecimals))
            throw new BusinessException("Quantidade aceita no máximo quatro casas decimais.");
        Money.EnsureValidAmount(unitPrice, "Preço unitário");

        var item = new QuoteItem
        {
            Id = Guid.NewGuid(),
            Type = type,
            Description = description.Trim(),
            Quantity = quantity,
            UnitPrice = unitPrice
        };
        Money.EnsureValidAmount(item.Subtotal, "Subtotal do item");
        return item;
    }
}
