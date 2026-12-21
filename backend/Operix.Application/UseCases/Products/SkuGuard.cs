using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

internal static class SkuGuard
{
    // RN-EST-005. A unique index repeats this check for two requests saving the same SKU at once.
    public static async Task EnsureAvailableAsync(
        IProductRepository productRepo, string? sku, Guid companyId, Guid? variantId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return;
        if (await productRepo.ExistsBySkuAsync(sku.Trim(), companyId, variantId, ct))
            throw new BusinessException("SKU já utilizado por outro produto.");
    }
}
