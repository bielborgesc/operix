using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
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

        var variantExists = product.Variants.Any(v => v.Id == variantId);
        if (!variantExists)
            throw new NotFoundException("Variante não encontrada.");

        var movements = await movementRepo.GetByVariantIdAsync(variantId, companyId, ct);

        return movements.Select(m => new StockMovementResponse(
            m.Id,
            m.ProductVariantId,
            m.Type,
            m.Quantity,
            m.Reason,
            m.SourceSaleId,
            m.CreatedByUserId,
            m.CreatedByUser?.Name ?? string.Empty,
            m.CreatedAt
        )).ToList();
    }
}
