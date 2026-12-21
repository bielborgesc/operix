using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateVariantUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, Guid productId, Guid variantId, UpdateVariantRequest request, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId)
            ?? throw new NotFoundException("Variante não encontrada.");

        // RN-EST-005: SKU must be unique per company (excluding current variant)
        if (!string.IsNullOrWhiteSpace(request.SKU))
        {
            if (await productRepo.ExistsBySKUAsync(request.SKU, companyId, variantId, ct))
                throw new BusinessException("SKU já cadastrado para esta empresa.");
        }

        if (request.StockQuantity < 0)
            throw new BusinessException("Quantidade em estoque não pode ser negativa.");
        if (request.MinStockAlert < 0)
            throw new BusinessException("Alerta de estoque mínimo não pode ser negativo.");

        variant.SKU = string.IsNullOrWhiteSpace(request.SKU) ? null : request.SKU.Trim();
        variant.PriceOverride = request.PriceOverride;
        variant.StockQuantity = request.StockQuantity;
        variant.MinStockAlert = request.MinStockAlert;
        variant.IsActive = request.IsActive;

        // Replace attribute values, resolving free-text pairs (creates rows when new)
        var newAttributeValues = new List<ProductVariantAttributeValue>();
        foreach (var attr in request.Attributes ?? [])
        {
            if (string.IsNullOrWhiteSpace(attr.AttributeName) || string.IsNullOrWhiteSpace(attr.Value))
                continue;
            var attrValue = await productRepo.GetOrCreateAttributeValueAsync(
                companyId, attr.AttributeName.Trim(), attr.Value.Trim(), ct);
            newAttributeValues.Add(new ProductVariantAttributeValue
            {
                ProductVariantId = variantId,
                ProductAttributeValueId = attrValue.Id
            });
        }
        variant.AttributeValues = newAttributeValues;

        await productRepo.UpdateAsync(product, ct);

        var updated = await productRepo.GetByIdAsync(productId, companyId, ct)!;
        return ProductMappingHelper.ToProductResponse(updated!);
    }
}
