using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class StockMovementRepository(AppDbContext db) : IStockMovementRepository
{
    public Task<List<StockMovement>> GetByVariantIdAsync(Guid variantId, Guid companyId, CancellationToken ct = default) =>
        db.StockMovements
            .AsNoTracking()
            .Include(m => m.CreatedByUser)
            .Where(m => m.ProductVariantId == variantId && m.CompanyId == companyId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(ct);

    public async Task AddRangeAsync(IEnumerable<StockMovement> movements, CancellationToken ct = default)
    {
        db.StockMovements.AddRange(movements);
        await db.SaveChangesAsync(ct);
    }
}
