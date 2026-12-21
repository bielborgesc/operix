using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Products;

public record UpdateProductRequest(
    Guid? CategoryId,
    [Required, StringLength(FieldLimits.Name)] string Name,
    [StringLength(FieldLimits.Description)] string? Description,
    [Range(FieldLimits.MinPositiveMoney, FieldLimits.MaxMoney)] decimal BasePrice,
    [Range(FieldLimits.MinPositiveMoney, FieldLimits.MaxMoney)] decimal? CostPrice,
    bool IsActive = true
);
