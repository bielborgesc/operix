using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class AdjustStockUseCase(
    IProductRepository productRepo,
    IProductVariantRepository variantRepo,
    IStockMovementRepository movementRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<StockMovementResponse> ExecuteAsync(
        CompanyRequester requester, Guid productId, Guid variantId,
        StockAdjustRequest request, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId)
            ?? throw new NotFoundException("Variante não encontrada.");

        var movement = StockMovement.ManualAdjustment(
            variant, request.Type, request.Quantity, request.Reason, requester.UserId, DateTime.UtcNow);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await StockChanges.ApplyAsync(variantRepo, movementRepo, variant, movement, ct);
            return movement.Id;
        }, ct);

        return GetStockMovementsUseCase.ToResponse(movement);
    }
}
