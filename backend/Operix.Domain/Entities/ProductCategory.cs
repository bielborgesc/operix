namespace Operix.Domain.Entities;

public class ProductCategory
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;

    public Company Company { get; set; } = null!;
    public ICollection<Product> Products { get; set; } = [];
}
