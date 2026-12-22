using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Products;

/// <summary>
/// Free-text attribute pair sent by the variant form (e.g. "Cor" / "Azul").
/// The backend resolves or creates the matching ProductAttribute and value.
/// </summary>
public record VariantAttributeInput(
    [Required, StringLength(FieldLimits.ShortText)] string AttributeName,
    [Required, StringLength(FieldLimits.ShortText)] string Value);
