using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Products;

internal static class StockChanges
{
    /// <summary>
    /// Applies the movement to the stored stock with a conditional update and records it.
    /// Must run inside a transaction, so the stock and its movement are saved together.
    /// </summary>
    public static async Task ApplyAsync(
        IProductVariantRepository variantRepo, IStockMovementRepository movementRepo,
        ProductVariant variant, StockMovement movement, CancellationToken ct)
    {
        if (!await variantRepo.TryChangeStockAsync(variant.Id, variant.CompanyId, movement.SignedQuantity, ct))
        {
            var available = await variantRepo.GetStockAsync(variant.Id, variant.CompanyId, ct);
            throw ProductVariant.InsufficientStock(variant.DisplayName, available);
        }

        await movementRepo.AddRangeAsync([movement], ct);
    }
}
