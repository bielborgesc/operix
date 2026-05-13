using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class AdjustStockUseCase(
    IProductRepository productRepo,
    IStockMovementRepository movementRepo)
{
    public async Task<StockMovementResponse> ExecuteAsync(
        Guid companyId, Guid userId, Guid productId, Guid variantId,
        StockAdjustRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 5)
            throw new BusinessException("Motivo é obrigatório e deve ter no mínimo 5 caracteres.");
        if (request.Quantity <= 0)
            throw new BusinessException("Quantidade deve ser maior que zero.");

        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId)
            ?? throw new NotFoundException("Variante não encontrada.");

        // RN-EST-002: stock cannot go below zero
        if (request.Type == StockMovementType.Out && variant.StockQuantity < request.Quantity)
            throw new BusinessException("Estoque insuficiente. Quantidade disponível: " + variant.StockQuantity);

        if (request.Type == StockMovementType.In)
            variant.StockQuantity += request.Quantity;
        else
            variant.StockQuantity -= request.Quantity;

        await productRepo.UpdateAsync(product, ct);

        var movement = new StockMovement
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            ProductVariantId = variantId,
            Type = request.Type,
            Quantity = request.Quantity,
            Reason = request.Reason.Trim(),
            SourceSaleId = null,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        await movementRepo.AddAsync(movement, ct);

        return new StockMovementResponse(
            movement.Id,
            movement.ProductVariantId,
            movement.Type,
            movement.Quantity,
            movement.Reason,
            movement.SourceSaleId,
            movement.CreatedByUserId,
            string.Empty, // user name loaded by GetStockMovementsUseCase
            movement.CreatedAt
        );
    }
}
