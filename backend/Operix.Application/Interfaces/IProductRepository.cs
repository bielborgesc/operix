using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IProductRepository
{
    Task<(List<Product> Items, int TotalCount)> GetPagedAsync(
        Guid companyId, string? search, Guid? categoryId, int page, int pageSize, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task DeleteAsync(Product product, CancellationToken ct = default);
    Task<bool> ExistsBySkuAsync(string sku, Guid companyId, Guid? excludeVariantId = null, CancellationToken ct = default);
    /// <summary>
    /// Inserts a new variant (and its attribute links) explicitly as Added —
    /// graph discovery via the product navigation marks client-keyed children
    /// as Modified and breaks the INSERT.
    /// </summary>
    Task AddVariantAsync(ProductVariant variant, CancellationToken ct = default);
    Task RemoveVariantAsync(ProductVariant variant, CancellationToken ct = default);
    /// <summary>
    /// Finds the ProductAttributeValue matching the attribute name + value for the company
    /// (case-insensitive), creating the attribute and/or value when they don't exist yet.
    /// </summary>
    Task<ProductAttributeValue> GetOrCreateAttributeValueAsync(
        Guid companyId, string attributeName, string value, CancellationToken ct = default);
    Task<bool> HasSaleItemsAsync(Guid productId, Guid companyId, CancellationToken ct = default);
    Task<bool> VariantHasSaleItemsAsync(Guid variantId, Guid companyId, CancellationToken ct = default);
    /// <summary>True when the variant was sold or has any stock movement.</summary>
    Task<bool> VariantHasHistoryAsync(Guid variantId, Guid companyId, CancellationToken ct = default);
}
