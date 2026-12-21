using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateProductCategoryUseCase(IProductCategoryRepository categoryRepo)
{
    public async Task<ProductCategoryResponse> ExecuteAsync(
        Guid companyId, Guid categoryId, ProductCategoryRequest request, CancellationToken ct = default)
    {
        var name = CategoryName.Validate(request.Name);
        var category = await categoryRepo.GetByIdAsync(categoryId, companyId, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");
        await CategoryName.EnsureAvailableAsync(categoryRepo, name, companyId, categoryId, ct);

        category.Name = name;
        await categoryRepo.UpdateAsync(category, ct);
        return GetProductCategoriesUseCase.ToResponse(category);
    }
}
