using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Products;

/// <summary>
/// StockQuantity is optional: when sent and different from the current stock, the difference is
/// recorded as a correction movement. Prefer the stock-adjust endpoint, which keeps the reason.
/// </summary>
public record UpdateVariantRequest(
    [StringLength(FieldLimits.Sku)] string? SKU,
    [Range(FieldLimits.MinPositiveMoney, FieldLimits.MaxMoney)] decimal? PriceOverride,
    [Range(0, FieldLimits.MaxQuantity)] decimal? StockQuantity,
    [Range(0, FieldLimits.MaxQuantity)] decimal MinStockAlert,
    bool IsActive,
    [MaxLength(FieldLimits.MaxVariantAttributes)] List<VariantAttributeInput>? Attributes
);
