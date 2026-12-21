using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Infrastructure.Persistence.Repositories;

public class ProductCategoryRepository(AppDbContext db) : IProductCategoryRepository
{
    public Task<List<ProductCategory>> GetAllAsync(Guid companyId, CancellationToken ct = default) =>
        db.ProductCategories
            .AsNoTracking()
            .Where(c => c.CompanyId == companyId)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

    public Task<ProductCategory?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default) =>
        db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id && c.CompanyId == companyId, ct);

    public async Task AddAsync(ProductCategory category, CancellationToken ct = default)
    {
        db.ProductCategories.Add(category);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ProductCategory category, CancellationToken ct = default)
    {
        db.ProductCategories.Update(category);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(ProductCategory category, CancellationToken ct = default)
    {
        db.ProductCategories.Remove(category);
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> NameExistsAsync(string name, Guid companyId, Guid? excludeCategoryId = null, CancellationToken ct = default)
    {
        var pattern = SearchPattern.Literal(name);
        return db.ProductCategories.AnyAsync(c =>
            c.CompanyId == companyId
            && (excludeCategoryId == null || c.Id != excludeCategoryId)
            && EF.Functions.ILike(EF.Functions.Unaccent(c.Name), EF.Functions.Unaccent(pattern), SearchPattern.Escape), ct);
    }

    public Task<int> CountProductsAsync(Guid categoryId, Guid companyId, CancellationToken ct = default) =>
        db.Products.CountAsync(p => p.CategoryId == categoryId && p.CompanyId == companyId, ct);
}
