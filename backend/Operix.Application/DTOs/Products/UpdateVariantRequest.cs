namespace Operix.Application.DTOs.Products;

public record UpdateVariantRequest(
    string? SKU,
    decimal? PriceOverride,
    decimal StockQuantity,
    decimal MinStockAlert,
    bool IsActive,
    List<VariantAttributeInput>? Attributes
);
