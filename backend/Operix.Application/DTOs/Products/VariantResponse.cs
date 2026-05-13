namespace Operix.Application.DTOs.Products;

public record VariantResponse(
    Guid Id,
    Guid ProductId,
    string? SKU,
    decimal? PriceOverride,
    decimal StockQuantity,
    decimal MinStockAlert,
    bool IsActive,
    List<VariantAttributeDto> AttributeValues
);
