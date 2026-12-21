using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateProductUseCase(IProductRepository productRepo, IProductCategoryRepository categoryRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, Guid productId, UpdateProductRequest request, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        await ProductCategoryGuard.EnsureBelongsToCompanyAsync(categoryRepo, request.CategoryId, companyId, ct);

        product.UpdateDetails(request.CategoryId, request.Name, request.Description,
            request.BasePrice, request.CostPrice, request.IsActive);
        await productRepo.UpdateAsync(product, ct);

        var saved = await productRepo.GetByIdAsync(productId, companyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved);
    }
}
