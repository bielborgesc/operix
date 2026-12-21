using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class CreateVariantUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, Guid productId, CreateVariantRequest request, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        // RN-EST-005: SKU must be unique per company
        if (!string.IsNullOrWhiteSpace(request.SKU))
        {
            if (await productRepo.ExistsBySKUAsync(request.SKU, companyId, null, ct))
                throw new BusinessException("SKU já cadastrado para esta empresa.");
        }

        if (request.StockQuantity < 0)
            throw new BusinessException("Quantidade em estoque não pode ser negativa.");
        if (request.MinStockAlert < 0)
            throw new BusinessException("Alerta de estoque mínimo não pode ser negativo.");

        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            SKU = string.IsNullOrWhiteSpace(request.SKU) ? null : request.SKU.Trim(),
            PriceOverride = request.PriceOverride,
            StockQuantity = request.StockQuantity,
            MinStockAlert = request.MinStockAlert,
            IsActive = request.IsActive
        };

        // Resolve free-text attribute pairs (creating attribute/value rows when new)
        foreach (var attr in request.Attributes ?? [])
        {
            if (string.IsNullOrWhiteSpace(attr.AttributeName) || string.IsNullOrWhiteSpace(attr.Value))
                continue;
            var attrValue = await productRepo.GetOrCreateAttributeValueAsync(
                companyId, attr.AttributeName.Trim(), attr.Value.Trim(), ct);
            variant.AttributeValues.Add(new ProductVariantAttributeValue
            {
                ProductVariantId = variant.Id,
                ProductAttributeValueId = attrValue.Id
            });
        }

        await productRepo.AddVariantAsync(variant, ct);

        // Reload to get full navigation properties
        var updated = await productRepo.GetByIdAsync(productId, companyId, ct)!;
        return ProductMappingHelper.ToProductResponse(updated!);
    }
}
