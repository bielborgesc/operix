using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class StockMovementRepository(AppDbContext db) : IStockMovementRepository
{
    public Task<List<StockMovement>> GetByVariantIdAsync(Guid variantId, Guid companyId, CancellationToken ct = default) =>
        db.StockMovements
            .Include(m => m.CreatedByUser)
            .Where(m => m.ProductVariantId == variantId && m.CompanyId == companyId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(StockMovement movement, CancellationToken ct = default)
    {
        await db.StockMovements.AddAsync(movement, ct);
        await db.SaveChangesAsync(ct);
    }
}
