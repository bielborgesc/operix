using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateProductUseCase(IProductRepository productRepo, IProductCategoryRepository categoryRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        CompanyRequester requester, Guid productId, UpdateProductRequest request, CancellationToken ct = default)
    {
        var companyId = requester.CompanyId;
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        await ProductCategoryGuard.EnsureBelongsToCompanyAsync(categoryRepo, request.CategoryId, companyId, ct);

        // The form of a technician has no cost price; keep the one the management set.
        var costPrice = requester.IsTechnician ? product.CostPrice : request.CostPrice;
        product.UpdateDetails(request.CategoryId, request.Name, request.Description,
            request.BasePrice, costPrice, request.IsActive);
        await productRepo.UpdateAsync(product, ct);

        var saved = await productRepo.GetByIdAsync(productId, companyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved, requester);
    }
}
