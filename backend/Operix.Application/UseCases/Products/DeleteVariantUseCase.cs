using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class DeleteVariantUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        Guid companyId, Guid productId, Guid variantId, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId)
            ?? throw new NotFoundException("Variante não encontrada.");

        // RN-EST-004: block deletion if there are linked sale items
        if (await productRepo.VariantHasSaleItemsAsync(variantId, ct))
            throw new BusinessException("Variante possui vendas vinculadas. Inative a variante em vez de excluir.");

        product.Variants.Remove(variant);
        await productRepo.UpdateAsync(product, ct);

        var updated = await productRepo.GetByIdAsync(productId, companyId, ct)!;
        return ProductMappingHelper.ToProductResponse(updated!);
    }
}
