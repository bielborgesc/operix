using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Products;

public class CreateProductUseCase(IProductRepository productRepo, IProductCategoryRepository categoryRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, CreateProductRequest request, CancellationToken ct = default)
    {
        await ProductCategoryGuard.EnsureBelongsToCompanyAsync(categoryRepo, request.CategoryId, companyId, ct);

        var product = Product.Create(companyId, request.CategoryId, request.Name, request.Description,
            request.BasePrice, request.CostPrice, request.IsActive, DateTime.UtcNow);
        await productRepo.AddAsync(product, ct);

        var saved = await productRepo.GetByIdAsync(product.Id, companyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved);
    }
}
