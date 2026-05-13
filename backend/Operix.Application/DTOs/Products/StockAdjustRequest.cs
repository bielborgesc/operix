using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Products;

public record StockAdjustRequest(
    decimal Quantity,
    StockMovementType Type,
    string Reason
);
