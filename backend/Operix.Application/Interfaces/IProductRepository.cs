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
    Task<bool> ExistsBySKUAsync(string sku, Guid companyId, Guid? excludeVariantId = null, CancellationToken ct = default);
    Task<bool> HasSaleItemsAsync(Guid productId, CancellationToken ct = default);
    Task<bool> VariantHasSaleItemsAsync(Guid variantId, CancellationToken ct = default);
}
