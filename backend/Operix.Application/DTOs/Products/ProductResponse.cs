using System.Text.Json.Serialization;
namespace Operix.Application.DTOs.Products;

public record ProductResponse(
    Guid Id,
    Guid CompanyId,
    Guid? CategoryId,
    string? CategoryName,
    string Name,
    string? Description,
    decimal BasePrice,
    // Left out of the JSON for technicians (and when there is no cost), so the field never reaches them.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? CostPrice,
    bool IsActive,
    DateTime CreatedAt,
    List<VariantResponse> Variants
);
