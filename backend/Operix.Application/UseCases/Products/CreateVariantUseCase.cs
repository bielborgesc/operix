using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class CreateVariantUseCase(
    IProductRepository productRepo,
    IStockMovementRepository movementRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<ProductResponse> ExecuteAsync(
        CompanyRequester requester, Guid productId, CreateVariantRequest request, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        await SkuGuard.EnsureAvailableAsync(productRepo, request.SKU, requester.CompanyId, null, ct);

        var variant = product.CreateVariant(request.SKU, request.PriceOverride, request.MinStockAlert, request.IsActive);
        var initialStock = variant.SetInitialStock(request.StockQuantity, requester.UserId, DateTime.UtcNow);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var attributeValueIds = await VariantAttributes.ResolveAsync(productRepo, requester.CompanyId, request.Attributes, ct);
            variant.ReplaceAttributeValues(attributeValueIds);
            await productRepo.AddVariantAsync(variant, ct);
            if (initialStock is not null)
                await movementRepo.AddRangeAsync([initialStock], ct);
            return variant.Id;
        }, ct);

        var saved = await productRepo.GetByIdAsync(productId, requester.CompanyId, ct) ?? product;
        return ProductMappingHelper.ToProductResponse(saved);
    }
}
