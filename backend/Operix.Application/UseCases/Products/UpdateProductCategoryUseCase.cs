using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateProductCategoryUseCase(IProductCategoryRepository categoryRepo)
{
    public async Task<ProductCategoryResponse> ExecuteAsync(
        Guid companyId, Guid categoryId, ProductCategoryRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");

        var category = await categoryRepo.GetByIdAsync(categoryId, companyId, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");

        category.Name = request.Name.Trim();
        await categoryRepo.UpdateAsync(category, ct);
        return GetProductCategoriesUseCase.ToResponse(category);
    }
}
