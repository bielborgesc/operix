namespace Operix.Application.DTOs.Products;

public record UpdateProductRequest(
    Guid? CategoryId,
    string Name,
    string? Description,
    decimal BasePrice,
    decimal? CostPrice,
    bool IsActive
);
