namespace Operix.Application.DTOs.Products;

/// <summary>
/// Free-text attribute pair sent by the variant form (e.g. "Cor" / "Azul").
/// The backend resolves or creates the matching ProductAttribute and value.
/// </summary>
public record VariantAttributeInput(string AttributeName, string Value);
