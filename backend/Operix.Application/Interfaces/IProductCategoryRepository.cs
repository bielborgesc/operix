using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IProductCategoryRepository
{
    Task<List<ProductCategory>> GetAllAsync(Guid companyId, CancellationToken ct = default);
    Task<ProductCategory?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task AddAsync(ProductCategory category, CancellationToken ct = default);
    Task UpdateAsync(ProductCategory category, CancellationToken ct = default);
    Task DeleteAsync(ProductCategory category, CancellationToken ct = default);
    /// <summary>True when another category of the company has this name, ignoring case and accents.</summary>
    Task<bool> NameExistsAsync(string name, Guid companyId, Guid? excludeCategoryId = null, CancellationToken ct = default);
    Task<int> CountProductsAsync(Guid categoryId, Guid companyId, CancellationToken ct = default);
}
