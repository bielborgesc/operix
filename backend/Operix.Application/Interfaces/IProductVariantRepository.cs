using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IProductVariantRepository
{
    /// <summary>
    /// Fetches the variant and its parent product (tracked by EF Core, so changes are saved with UoW).
    /// </summary>
    Task<ProductVariant?> GetTrackedAsync(Guid variantId, Guid companyId, CancellationToken ct = default);

    /// <summary>
    /// Atomically decrements stock only if there is enough available
    /// (conditional UPDATE in the database — safe under concurrent sales).
    /// Returns false when the variant no longer has sufficient stock.
    /// </summary>
    Task<bool> TryDecrementStockAsync(Guid variantId, decimal quantity, CancellationToken ct = default);
}
