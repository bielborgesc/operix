using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Products;

public record StockMovementResponse(
    Guid Id,
    Guid ProductVariantId,
    StockMovementType Type,
    decimal Quantity,
    string? Reason,
    Guid? SourceSaleId,
    Guid CreatedByUserId,
    string CreatedByUserName,
    DateTime CreatedAt
);
