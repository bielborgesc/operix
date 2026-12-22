using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class CreateProductCategoryUseCase(IProductCategoryRepository categoryRepo)
{
    public async Task<ProductCategoryResponse> ExecuteAsync(
        Guid companyId, ProductCategoryRequest request, CancellationToken ct = default)
    {
        var name = CategoryName.Validate(request.Name);
        await CategoryName.EnsureAvailableAsync(categoryRepo, name, companyId, null, ct);

        var category = new ProductCategory { Id = Guid.NewGuid(), CompanyId = companyId, Name = name };
        await categoryRepo.AddAsync(category, ct);
        return GetProductCategoriesUseCase.ToResponse(category);
    }
}
