using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ProductVariantRepository(AppDbContext db) : IProductVariantRepository
{
    /// <summary>
    /// Returns a tracked ProductVariant including its parent Product and attribute values.
    /// Companyid check is done via the parent Product.
    /// </summary>
    public Task<ProductVariant?> GetTrackedAsync(Guid variantId, Guid companyId, CancellationToken ct = default) =>
        db.ProductVariants
            .Include(v => v.Product)
            .Include(v => v.AttributeValues)
                .ThenInclude(av => av.AttributeValue)
                    .ThenInclude(av => av.Attribute)
            .FirstOrDefaultAsync(v => v.Id == variantId && v.Product.CompanyId == companyId, ct);

    public async Task<bool> TryDecrementStockAsync(Guid variantId, decimal quantity, CancellationToken ct = default)
    {
        // Conditional UPDATE: the WHERE clause guarantees stock never goes negative even
        // under concurrent sales of the same variant (RN-EST-002). Runs inside the
        // ambient transaction opened by the use case's UnitOfWork.
        var updated = await db.ProductVariants
            .Where(v => v.Id == variantId && v.StockQuantity >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(
                v => v.StockQuantity, v => v.StockQuantity - quantity), ct);
        return updated == 1;
    }
}
