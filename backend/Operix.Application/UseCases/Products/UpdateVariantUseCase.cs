using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class UpdateVariantUseCase(
    IProductRepository productRepo,
    IProductVariantRepository variantRepo,
    IStockMovementRepository movementRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<ProductResponse> ExecuteAsync(
        CompanyRequester requester, Guid productId, Guid variantId, UpdateVariantRequest request, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId)
            ?? throw new NotFoundException("Variante não encontrada.");
        await SkuGuard.EnsureAvailableAsync(productRepo, request.SKU, requester.CompanyId, variantId, ct);

        variant.UpdateDetails(request.SKU, request.PriceOverride, request.MinStockAlert, request.IsActive);
        var correction = request.StockQuantity is { } newStock
            ? StockMovement.Correction(variant, newStock, requester.UserId, DateTime.UtcNow)
            : null;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var attributeValueIds = await VariantAttributes.ResolveAsync(productRepo, requester.CompanyId, request.Attributes, ct);
            variant.ReplaceAttributeValues(attributeValueIds);
            await productRepo.UpdateAsync(product, ct);
            if (correction is not null)
                await StockChanges.ApplyAsync(variantRepo, movementRepo, variant, correction, ct);
            return variant.Id;
        }, ct);

        var saved = await productRepo.GetByIdAsync(productId, requester.CompanyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved, requester);
    }
}
