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
}
