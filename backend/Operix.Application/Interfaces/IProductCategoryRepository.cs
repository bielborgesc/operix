using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IProductCategoryRepository
{
    Task<List<ProductCategory>> GetAllAsync(Guid companyId, CancellationToken ct = default);
    Task<ProductCategory?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(ProductCategory category, CancellationToken ct = default);
    Task UpdateAsync(ProductCategory category, CancellationToken ct = default);
    Task DeleteAsync(ProductCategory category, CancellationToken ct = default);
    Task<int> CountProductsAsync(Guid categoryId, Guid companyId, CancellationToken ct = default);
}
