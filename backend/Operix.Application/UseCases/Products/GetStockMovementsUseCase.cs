using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class GetStockMovementsUseCase(
    IProductRepository productRepo,
    IStockMovementRepository movementRepo)
{
    public async Task<List<StockMovementResponse>> ExecuteAsync(
        Guid companyId, Guid productId, Guid variantId, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        if (product.Variants.All(v => v.Id != variantId))
            throw new NotFoundException("Variante não encontrada.");

        var movements = await movementRepo.GetByVariantIdAsync(variantId, companyId, ct);
        return movements.Select(ToResponse).ToList();
    }

    internal static StockMovementResponse ToResponse(StockMovement m) => new(
        m.Id,
        m.ProductVariantId,
        m.Type,
        m.Quantity,
        m.Reason,
        m.SourceSaleId,
        m.CreatedByUserId,
        m.CreatedByUser?.Name ?? string.Empty,
        m.CreatedAt);
}
