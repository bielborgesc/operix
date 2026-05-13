namespace Operix.Domain.Entities;

public class ProductAttribute
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;

    public Company Company { get; set; } = null!;
    public ICollection<ProductAttributeValue> Values { get; set; } = [];
}
