using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Products;

public class CreateProductUseCase(IProductRepository productRepo, IProductCategoryRepository categoryRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        CompanyRequester requester, CreateProductRequest request, CancellationToken ct = default)
    {
        var companyId = requester.CompanyId;
        // Technicians do not see the cost price, so they do not set it either.
        var costPrice = requester.IsTechnician ? null : request.CostPrice;
        await ProductCategoryGuard.EnsureBelongsToCompanyAsync(categoryRepo, request.CategoryId, companyId, ct);

        var product = Product.Create(companyId, request.CategoryId, request.Name, request.Description,
            request.BasePrice, costPrice, request.IsActive, DateTime.UtcNow);
        await productRepo.AddAsync(product, ct);

        var saved = await productRepo.GetByIdAsync(product.Id, companyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved, requester);
    }
}
