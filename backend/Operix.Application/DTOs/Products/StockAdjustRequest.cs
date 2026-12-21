using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Products;

public record StockAdjustRequest(
    [Range(FieldLimits.MinPositiveQuantity, FieldLimits.MaxQuantity)] decimal Quantity,
    [EnumDataType(typeof(StockMovementType))] StockMovementType Type,
    [Required, StringLength(FieldLimits.Description)] string Reason
);
