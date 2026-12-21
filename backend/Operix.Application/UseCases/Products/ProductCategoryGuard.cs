using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

internal static class ProductCategoryGuard
{
    // A category id from another company must not be linked: it would leak across tenants.
    public static async Task EnsureBelongsToCompanyAsync(
        IProductCategoryRepository categoryRepo, Guid? categoryId, Guid companyId, CancellationToken ct)
    {
        if (categoryId is null)
            return;
        _ = await categoryRepo.GetByIdAsync(categoryId.Value, companyId, ct)
            ?? throw new NotFoundException("Categoria não encontrada.");
    }
}
