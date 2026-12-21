using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

/// <summary>Every change of a variant's stock leaves one movement, so the stock can always be explained.</summary>
public class StockMovement
{
    // RN-EST-003: a manual adjustment must say why it was made.
    public const int MinReasonLength = 5;
    public const string InitialStockReason = "Estoque inicial";
    public const string CorrectionReason = "Correção pelo cadastro da variante";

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

    public decimal SignedQuantity => Type == StockMovementType.In ? Quantity : -Quantity;

    public static StockMovement ManualAdjustment(
        ProductVariant variant, StockMovementType type, decimal quantity, string reason, Guid userId, DateTime now)
    {
        var trimmedReason = reason?.Trim() ?? string.Empty;
        if (trimmedReason.Length < MinReasonLength)
            throw new BusinessException($"Motivo é obrigatório e deve ter no mínimo {MinReasonLength} caracteres.");
        Common.Quantity.EnsurePositive(quantity, "Quantidade");
        if (type == StockMovementType.Out && variant.StockQuantity < quantity)
            throw ProductVariant.InsufficientStock(variant.DisplayName, variant.StockQuantity);

        return New(variant.CompanyId, variant.Id, type, quantity, trimmedReason, userId, now);
    }

    public static StockMovement InitialStock(ProductVariant variant, decimal quantity, Guid userId, DateTime now)
    {
        Common.Quantity.EnsurePositive(quantity, "Quantidade em estoque");
        return New(variant.CompanyId, variant.Id, StockMovementType.In, quantity, InitialStockReason, userId, now);
    }

    /// <summary>
    /// The movement that takes the variant from its current stock to <paramref name="newQuantity"/>,
    /// or null when nothing changes.
    /// </summary>
    public static StockMovement? Correction(ProductVariant variant, decimal newQuantity, Guid userId, DateTime now)
    {
        Common.Quantity.EnsureValid(newQuantity, "Quantidade em estoque");
        var difference = newQuantity - variant.StockQuantity;
        if (difference == 0)
            return null;

        var type = difference > 0 ? StockMovementType.In : StockMovementType.Out;
        return New(variant.CompanyId, variant.Id, type, Math.Abs(difference), CorrectionReason, userId, now);
    }

    internal static StockMovement ForSaleItem(Sale sale, SaleItem item, DateTime now)
    {
        var movement = New(sale.CompanyId, item.ProductVariantId, StockMovementType.Out, item.Quantity,
            $"Venda {sale.Number}", sale.SoldByUserId, now);
        movement.SourceSaleId = sale.Id;
        return movement;
    }

    internal static StockMovement ForSaleReturn(Sale sale, SaleItem item, Guid userId, DateTime now)
    {
        var movement = New(sale.CompanyId, item.ProductVariantId, StockMovementType.In, item.Quantity,
            $"Cancelamento da venda {sale.Number}", userId, now);
        movement.SourceSaleId = sale.Id;
        return movement;
    }

    private static StockMovement New(
        Guid companyId, Guid variantId, StockMovementType type, decimal quantity, string reason, Guid userId, DateTime now) => new()
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            ProductVariantId = variantId,
            Type = type,
            Quantity = quantity,
            Reason = reason,
            CreatedByUserId = userId,
            CreatedAt = now
        };
}
