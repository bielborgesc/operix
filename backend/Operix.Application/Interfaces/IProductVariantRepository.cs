using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IProductVariantRepository
{
    /// <summary>The variant with its product and attributes, only when it belongs to the company.</summary>
    Task<ProductVariant?> GetByIdAsync(Guid variantId, Guid companyId, CancellationToken ct = default);

    /// <summary>
    /// Adds <paramref name="delta"/> (negative to remove) to the stock in one conditional UPDATE,
    /// which only runs when the result stays at zero or above. Returns false when there was not
    /// enough stock — safe under concurrent sales and adjustments (RN-EST-002).
    /// </summary>
    Task<bool> TryChangeStockAsync(Guid variantId, Guid companyId, decimal delta, CancellationToken ct = default);

    /// <summary>The stock as stored now, read without the change tracker.</summary>
    Task<decimal> GetStockAsync(Guid variantId, Guid companyId, CancellationToken ct = default);
}
