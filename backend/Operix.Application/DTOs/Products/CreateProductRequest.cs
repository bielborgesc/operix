namespace Operix.Application.DTOs.Products;

public record CreateProductRequest(
    Guid? CategoryId,
    string Name,
    string? Description,
    decimal BasePrice,
    decimal? CostPrice,
    bool IsActive
);
