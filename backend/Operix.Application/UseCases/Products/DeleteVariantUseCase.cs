using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class DeleteVariantUseCase(IProductRepository productRepo)
{
    public async Task<ProductResponse> ExecuteAsync(
        CompanyRequester requester, Guid productId, Guid variantId, CancellationToken ct = default)
    {
        var companyId = requester.CompanyId;
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId)
            ?? throw new NotFoundException("Variante não encontrada.");

        product.EnsureCanRemoveVariant();
        // RN-EST-004
        if (await productRepo.VariantHasSaleItemsAsync(variantId, companyId, ct))
            throw new BusinessException("Variante possui vendas vinculadas. Inative a variante em vez de excluir.");

        await productRepo.RemoveVariantAsync(variant, ct);

        var saved = await productRepo.GetByIdAsync(productId, companyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved, requester);
    }
}
