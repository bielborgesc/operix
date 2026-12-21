using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IStockMovementRepository
{
    Task<List<StockMovement>> GetByVariantIdAsync(Guid variantId, Guid companyId, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<StockMovement> movements, CancellationToken ct = default);
}
