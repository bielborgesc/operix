namespace Operix.Domain.Entities;

public class ProductAttributeValue
{
    public Guid Id { get; set; }
    public Guid AttributeId { get; set; }
    public string Value { get; set; } = string.Empty;

    public ProductAttribute Attribute { get; set; } = null!;
    public ICollection<ProductVariantAttributeValue> VariantAttributeValues { get; set; } = [];
}
