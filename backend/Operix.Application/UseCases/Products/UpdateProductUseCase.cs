using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateProductUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, Guid productId, UpdateProductRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");
        if (request.BasePrice < 0)
            throw new BusinessException("Preço base não pode ser negativo.");

        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        product.CategoryId = request.CategoryId;
        product.Name = request.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        product.BasePrice = request.BasePrice;
        product.CostPrice = request.CostPrice;
        product.IsActive = request.IsActive;

        await productRepo.UpdateAsync(product, ct);
        return ProductMappingHelper.ToProductResponse(product);
    }
}
