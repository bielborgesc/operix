namespace Operix.Application.DTOs.Products;

public record ProductResponse(
    Guid Id,
    Guid CompanyId,
    Guid? CategoryId,
    string? CategoryName,
    string Name,
    string? Description,
    decimal BasePrice,
    decimal? CostPrice,
    bool IsActive,
    DateTime CreatedAt,
    List<VariantResponse> Variants
);
