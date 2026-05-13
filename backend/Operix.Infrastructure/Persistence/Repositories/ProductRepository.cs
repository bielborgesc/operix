using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ProductRepository(AppDbContext db) : IProductRepository
{
    public async Task<(List<Product> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, Guid? categoryId,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Products
            .Include(p => p.Category)
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues)
                    .ThenInclude(av => av.AttributeValue)
                        .ThenInclude(av => av.Attribute)
            .Where(p => p.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(lower) ||
                p.Variants.Any(v => v.SKU != null && v.SKU.ToLower().Contains(lower)));
        }

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Product?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.Products
            .Include(p => p.Category)
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues)
                    .ThenInclude(av => av.AttributeValue)
                        .ThenInclude(av => av.Attribute)
            .FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == companyId, ct);

    public async Task AddAsync(Product product, CancellationToken ct = default)
    {
        await db.Products.AddAsync(product, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        db.Products.Update(product);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Product product, CancellationToken ct = default)
    {
        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> ExistsBySKUAsync(string sku, Guid companyId, Guid? excludeVariantId = null, CancellationToken ct = default)
    {
        var query = db.ProductVariants
            .Where(v => v.Product.CompanyId == companyId && v.SKU == sku);

        if (excludeVariantId.HasValue)
            query = query.Where(v => v.Id != excludeVariantId.Value);

        return query.AnyAsync(ct);
    }

    public Task<bool> HasSaleItemsAsync(Guid productId, CancellationToken ct = default)
    {
        // Currently no SaleItem table exists — reserved for PDV module.
        // When the PDV module is implemented, add the check here.
        return Task.FromResult(false);
    }

    public Task<bool> VariantHasSaleItemsAsync(Guid variantId, CancellationToken ct = default)
    {
        // Currently no SaleItem table exists — reserved for PDV module.
        return Task.FromResult(false);
    }
}
