using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class CreateProductUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, CreateProductRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");
        if (request.BasePrice < 0)
            throw new BusinessException("Preço base não pode ser negativo.");

        var product = new Product
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            BasePrice = request.BasePrice,
            CostPrice = request.CostPrice,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        // RN-PDV decision 7 / P2: when creating a product without variants,
        // automatically create one implicit variant (no attributes, null SKU, null PriceOverride).
        var implicitVariant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            SKU = null,
            PriceOverride = null,
            StockQuantity = 0,
            MinStockAlert = 0,
            IsActive = true
        };
        product.Variants.Add(implicitVariant);

        await productRepo.AddAsync(product, ct);
        return ProductMappingHelper.ToProductResponse(product);
    }
}
