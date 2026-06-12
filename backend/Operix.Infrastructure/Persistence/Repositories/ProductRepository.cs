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
        // Update() força o estado do grafo inteiro e marca filhos novos com Guid
        // preenchido como Modified (em vez de Added), quebrando o INSERT de novas
        // variantes. Para entidades já rastreadas, DetectChanges resolve sozinho.
        if (db.Entry(product).State == EntityState.Detached)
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

    public async Task AddVariantAsync(ProductVariant variant, CancellationToken ct = default)
    {
        db.ProductVariants.Add(variant);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProductAttributeValue> GetOrCreateAttributeValueAsync(
        Guid companyId, string attributeName, string value, CancellationToken ct = default)
    {
        var attribute = await db.ProductAttributes
            .Include(a => a.Values)
            .FirstOrDefaultAsync(
                a => a.CompanyId == companyId && a.Name.ToLower() == attributeName.ToLower(), ct);

        if (attribute == null)
        {
            attribute = new ProductAttribute
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Name = attributeName
            };
            db.ProductAttributes.Add(attribute);
        }

        var attrValue = attribute.Values
            .FirstOrDefault(v => v.Value.Equals(value, StringComparison.OrdinalIgnoreCase));

        if (attrValue == null)
        {
            attrValue = new ProductAttributeValue
            {
                Id = Guid.NewGuid(),
                AttributeId = attribute.Id,
                Value = value
            };
            attribute.Values.Add(attrValue);
            db.ProductAttributeValues.Add(attrValue);
        }

        await db.SaveChangesAsync(ct);
        return attrValue;
    }

    public Task<bool> HasSaleItemsAsync(Guid productId, CancellationToken ct = default) =>
        db.SaleItems.AnyAsync(
            si => si.ProductVariant.ProductId == productId, ct);

    public Task<bool> VariantHasSaleItemsAsync(Guid variantId, CancellationToken ct = default) =>
        db.SaleItems.AnyAsync(si => si.ProductVariantId == variantId, ct);
}
