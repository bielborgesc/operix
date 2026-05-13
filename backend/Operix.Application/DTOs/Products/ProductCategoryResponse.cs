namespace Operix.Application.DTOs.Products;

public record ProductCategoryResponse(
    Guid Id,
    Guid CompanyId,
    string Name
);
