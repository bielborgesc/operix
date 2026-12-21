using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class GetProductByIdUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(CompanyRequester requester, Guid productId, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        return ProductMappingHelper.ToProductResponse(product, requester);
    }
}
