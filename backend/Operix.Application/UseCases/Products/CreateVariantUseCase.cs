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
            IsActive = request.IsActive,
            AttributeValues = request.AttributeValueIds
                .Select(avId => new ProductVariantAttributeValue { ProductAttributeValueId = avId })
                .ToList()
        };

        // Set back-reference
        foreach (var av in variant.AttributeValues)
            av.ProductVariantId = variant.Id;

        product.Variants.Add(variant);
        await productRepo.UpdateAsync(product, ct);

        // Reload to get full navigation properties
        var updated = await productRepo.GetByIdAsync(productId, companyId, ct)!;
        return ProductMappingHelper.ToProductResponse(updated!);
    }
}
