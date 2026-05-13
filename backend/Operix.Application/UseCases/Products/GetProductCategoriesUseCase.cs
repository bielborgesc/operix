using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Products;

public class GetProductCategoriesUseCase(IProductCategoryRepository categoryRepo)
{
    public async Task<List<ProductCategoryResponse>> ExecuteAsync(Guid companyId, CancellationToken ct = default)
    {
        var categories = await categoryRepo.GetAllAsync(companyId, ct);
        return categories.Select(ToResponse).ToList();
    }

    internal static ProductCategoryResponse ToResponse(Domain.Entities.ProductCategory c) =>
        new(c.Id, c.CompanyId, c.Name);
}
