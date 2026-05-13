using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class DeleteProductCategoryUseCase(IProductCategoryRepository categoryRepo)
{
    public async Task ExecuteAsync(Guid companyId, Guid categoryId, CancellationToken ct = default)
    {
        var category = await categoryRepo.GetByIdAsync(categoryId, companyId, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");

        var productCount = await categoryRepo.CountProductsAsync(categoryId, ct);
        if (productCount > 0)
            throw new BusinessException("Não é possível excluir uma categoria com produtos vinculados.");

        await categoryRepo.DeleteAsync(category, ct);
    }
}
