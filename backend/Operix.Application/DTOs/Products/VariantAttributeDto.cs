namespace Operix.Application.DTOs.Products;

public record VariantAttributeDto(
    Guid AttributeValueId,
    string AttributeName,
    string Value
);
