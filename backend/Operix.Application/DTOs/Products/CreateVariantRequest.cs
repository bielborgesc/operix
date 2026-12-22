using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Products;

/// <summary>StockQuantity is the initial stock; it is recorded as an "Estoque inicial" movement.</summary>
public record CreateVariantRequest(
    [StringLength(FieldLimits.Sku)] string? SKU,
    [Range(FieldLimits.MinPositiveMoney, FieldLimits.MaxMoney)] decimal? PriceOverride,
    [Range(0, FieldLimits.MaxQuantity)] decimal StockQuantity,
    [Range(0, FieldLimits.MaxQuantity)] decimal MinStockAlert,
    bool IsActive,
    [MaxLength(FieldLimits.MaxVariantAttributes)] List<VariantAttributeInput>? Attributes
);
