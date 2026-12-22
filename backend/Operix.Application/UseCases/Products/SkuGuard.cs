using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

internal static class SkuGuard
{
    // RN-EST-005. A unique index repeats this check for two requests saving the same SKU at once.
    public static async Task EnsureAvailableAsync(
        IProductRepository productRepo, string? sku, Guid companyId, Guid? variantId, CancellationToken ct)
    {
        var normalized = ProductVariant.NormalizeSku(sku);
        if (normalized is null)
            return;
        if (await productRepo.ExistsBySkuAsync(normalized, companyId, variantId, ct))
            throw new BusinessException("SKU já utilizado por outro produto.");
    }
}
