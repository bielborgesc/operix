using Operix.Application.DTOs.Products;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Products;

internal static class ProductMappingHelper
{
    internal static VariantResponse ToVariantResponse(ProductVariant v) => new(
        v.Id,
        v.ProductId,
        v.SKU,
        v.PriceOverride,
        v.StockQuantity,
        v.MinStockAlert,
        v.IsActive,
        v.AttributeValues
            .Select(av => new VariantAttributeDto(
                av.ProductAttributeValueId,
                av.AttributeValue?.Attribute?.Name ?? string.Empty,
                av.AttributeValue?.Value ?? string.Empty))
            .ToList()
    );

    internal static ProductResponse ToProductResponse(Product p) => new(
        p.Id,
        p.CompanyId,
        p.CategoryId,
        p.Category?.Name,
        p.Name,
        p.Description,
        p.BasePrice,
        p.CostPrice,
        p.IsActive,
        p.CreatedAt,
        p.Variants.Select(ToVariantResponse).ToList()
    );
}
