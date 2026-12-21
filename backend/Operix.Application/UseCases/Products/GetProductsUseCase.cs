using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Products;

public class GetProductsUseCase(IProductRepository productRepo)
{
    public async Task<PagedResponse<ProductResponse>> ExecuteAsync(
        CompanyRequester requester, string? search, Guid? categoryId,
        int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var (items, total) = await productRepo.GetPagedAsync(requester.CompanyId, search, categoryId, page, pageSize, ct);
        return new PagedResponse<ProductResponse>(
            items.Select(p => ProductMappingHelper.ToProductResponse(p, requester)).ToList(),
            total, page, pageSize, Paging.TotalPages(total, pageSize));
    }
}
