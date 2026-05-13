using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IProductVariantRepository
{
    /// <summary>
    /// Fetches the variant and its parent product (tracked by EF Core, so changes are saved with UoW).
    /// </summary>
    Task<ProductVariant?> GetTrackedAsync(Guid variantId, Guid companyId, CancellationToken ct = default);
}
