using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class DeleteProductCategoryUseCase(IProductCategoryRepository categoryRepo)
{
    public async Task ExecuteAsync(Guid companyId, Guid categoryId, CancellationToken ct = default)
    {
        var category = await categoryRepo.GetByIdAsync(categoryId, companyId, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");

        // RN-EST-009
        var productCount = await categoryRepo.CountProductsAsync(categoryId, companyId, ct);
        if (productCount > 0)
            throw new BusinessException(productCount == 1
                ? "Não é possível excluir: 1 produto usa esta categoria."
                : $"Não é possível excluir: {productCount} produtos usam esta categoria.");

        await categoryRepo.DeleteAsync(category, ct);
    }
}
