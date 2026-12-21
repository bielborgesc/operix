using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class GetProductByIdUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(Guid companyId, Guid productId, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        return ProductMappingHelper.ToProductResponse(product);
    }
}
