using Operix.Domain.Common;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class Product
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public decimal? CostPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public ProductCategory? Category { get; set; }
    public ICollection<ProductVariant> Variants { get; set; } = [];

    /// <summary>
    /// Creates a product with one variant without attributes, so a simple product can be sold
    /// right away (decision 7 of the PDV plan). Stock only enters through stock movements.
    /// </summary>
    public static Product Create(
        Guid companyId, Guid? categoryId, string name, string? description,
        decimal basePrice, decimal? costPrice, bool isActive, DateTime now)
    {
        var product = new Product { Id = Guid.NewGuid(), CompanyId = companyId, CreatedAt = now };
        product.UpdateDetails(categoryId, name, description, basePrice, costPrice, isActive);
        product.Variants.Add(product.CreateVariant(sku: null, priceOverride: null, minStockAlert: 0, isActive: true));
        return product;
    }

    public void UpdateDetails(
        Guid? categoryId, string name, string? description, decimal basePrice, decimal? costPrice, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessException("Nome é obrigatório.");
        EnsurePositivePrice(basePrice, "Preço base");
        if (costPrice.HasValue)
            EnsurePositivePrice(costPrice.Value, "Preço de custo");

        CategoryId = categoryId;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        BasePrice = basePrice;
        CostPrice = costPrice;
        IsActive = isActive;
    }

    /// <summary>
    /// Builds a new variant of this product. It is not added to <see cref="Variants"/>: the
    /// repository inserts it, so the database stays the only source of the product's variants.
    /// </summary>
    public ProductVariant CreateVariant(string? sku, decimal? priceOverride, decimal minStockAlert, bool isActive)
    {
        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            CompanyId = CompanyId,
            ProductId = Id,
            Product = this
        };
        variant.UpdateDetails(sku, priceOverride, minStockAlert, isActive);
        return variant;
    }

    /// <summary>
    /// Decision 7 of the PDV plan: the implicit variant only stands in while the product has no
    /// real variant. Returns it when it is still untouched and can give way to the first real one;
    /// the caller also checks that it has no sales or movements.
    /// </summary>
    public ProductVariant? ReplaceableImplicitVariant() =>
        Variants.Count == 1 && Variants.Single().IsBlank ? Variants.Single() : null;

    // Without a variant the product could never be sold again.
    public void EnsureCanRemoveVariant()
    {
        if (Variants.Count <= 1)
            throw new BusinessException("O produto precisa ter ao menos uma variante. Inative-a em vez de excluir.");
    }

    // RN-EST-008: prices are positive; a free product is sold with a discount instead.
    internal static void EnsurePositivePrice(decimal price, string fieldName)
    {
        if (price <= 0)
            throw new BusinessException($"{fieldName} deve ser maior que zero.");
        Money.EnsureValidAmount(price, fieldName);
    }
}
