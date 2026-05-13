using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Products;

public class GetProductsUseCase(IProductRepository productRepo)
{
    public async Task<PagedResponse<ProductResponse>> ExecuteAsync(
        Guid companyId, string? search, Guid? categoryId,
        int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var (items, total) = await productRepo.GetPagedAsync(companyId, search, categoryId, page, pageSize, ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponse<ProductResponse>(
            items.Select(ProductMappingHelper.ToProductResponse).ToList(),
            total, page, pageSize, totalPages);
    }
}
