namespace Operix.Application.DTOs.Products;

public record CreateVariantRequest(
    string? SKU,
    decimal? PriceOverride,
    decimal StockQuantity,
    decimal MinStockAlert,
    bool IsActive,
    List<VariantAttributeInput>? Attributes
);
