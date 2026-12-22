namespace Operix.Domain.Entities;

/// <summary>
/// Join table between ProductVariant and ProductAttributeValue.
/// </summary>
public class ProductVariantAttributeValue
{
    public Guid ProductVariantId { get; set; }
    public Guid ProductAttributeValueId { get; set; }

    public ProductVariant Variant { get; set; } = null!;
    public ProductAttributeValue AttributeValue { get; set; } = null!;
}
