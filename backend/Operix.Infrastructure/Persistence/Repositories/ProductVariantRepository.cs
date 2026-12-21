using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ProductVariantRepository(AppDbContext db) : IProductVariantRepository
{
    public Task<ProductVariant?> GetByIdAsync(Guid variantId, Guid companyId, CancellationToken ct = default) =>
        db.ProductVariants
            .Include(v => v.Product)
            .Include(v => v.AttributeValues)
                .ThenInclude(av => av.AttributeValue)
                    .ThenInclude(av => av.Attribute)
            .FirstOrDefaultAsync(v => v.Id == variantId && v.CompanyId == companyId, ct);

    public async Task<bool> TryChangeStockAsync(Guid variantId, Guid companyId, decimal delta, CancellationToken ct = default)
    {
        // The WHERE clause is evaluated on the locked row, so concurrent sales and adjustments
        // queue up and none of them can take the stock below zero.
        var newStock = await db.Database.SqlQuery<decimal>($"""
            UPDATE "ProductVariants" SET "StockQuantity" = "StockQuantity" + {delta}
            WHERE "Id" = {variantId} AND "CompanyId" = {companyId} AND "StockQuantity" + {delta} >= 0
            RETURNING "StockQuantity" AS "Value"
            """).ToListAsync(ct);
        if (newStock.Count == 0)
            return false;

        SyncTrackedStock(variantId, newStock[0]);
        return true;
    }

    public Task<decimal> GetStockAsync(Guid variantId, Guid companyId, CancellationToken ct = default) =>
        db.ProductVariants.AsNoTracking()
            .Where(v => v.Id == variantId && v.CompanyId == companyId)
            .Select(v => v.StockQuantity)
            .FirstOrDefaultAsync(ct);

    // A variant loaded earlier in this request keeps the stored value, marked unchanged,
    // so a later SaveChanges never writes an old stock back.
    private void SyncTrackedStock(Guid variantId, decimal stock)
    {
        var tracked = db.ProductVariants.Local.FirstOrDefault(v => v.Id == variantId);
        if (tracked is null)
            return;

        var property = db.Entry(tracked).Property(v => v.StockQuantity);
        property.CurrentValue = stock;
        property.OriginalValue = stock;
        property.IsModified = false;
    }
}
