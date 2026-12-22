using Operix.Domain.Common;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class ProductVariant
{
    public Guid Id { get; set; }
    // Copied from the product so SKU uniqueness and tenant filters work on this table alone.
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; set; }
    public string? SKU { get; set; }
    public decimal? PriceOverride { get; set; }
    // Changed only by atomic database updates (see IProductVariantRepository), never written back from memory.
    public decimal StockQuantity { get; set; }
    public decimal MinStockAlert { get; set; }
    public bool IsActive { get; set; } = true;

    public Product Product { get; set; } = null!;
    public ICollection<ProductVariantAttributeValue> AttributeValues { get; set; } = [];
    public ICollection<StockMovement> StockMovements { get; set; } = [];

    /// <summary>SKUs are stored trimmed and in capitals, so "cam-001" and "CAM-001" are the same code (RN-EST-005).</summary>
    public static string? NormalizeSku(string? sku) =>
        string.IsNullOrWhiteSpace(sku) ? null : sku.Trim().ToUpperInvariant();

    /// <summary>The variant created with the product: no SKU, own price, attributes or stock.</summary>
    public bool IsBlank => SKU is null && PriceOverride is null && AttributeValues.Count == 0 && StockQuantity == 0;

    public decimal UnitPrice => PriceOverride ?? Product.BasePrice;

    // RN-EST-006: an inactive product hides all of its variants.
    public bool IsSellable => IsActive && Product.IsActive;

    /// <summary>Attribute pairs such as "Cor: Azul, Tamanho: M", or null for a variant without attributes.</summary>
    public string? AttributesDescription => AttributeValues.Count == 0
        ? null
        : string.Join(", ", AttributeValues.Select(a => $"{a.AttributeValue.Attribute.Name}: {a.AttributeValue.Value}"));

    public string DisplayName => AttributesDescription is null ? Product.Name : $"{Product.Name} ({AttributesDescription})";

    public void UpdateDetails(string? sku, decimal? priceOverride, decimal minStockAlert, bool isActive)
    {
        if (priceOverride.HasValue)
            Product.EnsurePositivePrice(priceOverride.Value, "Preço da variante");
        Quantity.EnsureValid(minStockAlert, "Alerta de estoque mínimo");

        SKU = NormalizeSku(sku);
        PriceOverride = priceOverride;
        MinStockAlert = minStockAlert;
        IsActive = isActive;
    }

    /// <summary>Links the variant to exactly these attribute values, keeping the links that stay.</summary>
    public void ReplaceAttributeValues(IReadOnlyCollection<Guid> attributeValueIds)
    {
        foreach (var link in AttributeValues.Where(a => !attributeValueIds.Contains(a.ProductAttributeValueId)).ToList())
            AttributeValues.Remove(link);

        foreach (var id in attributeValueIds.Where(id => AttributeValues.All(a => a.ProductAttributeValueId != id)))
            AttributeValues.Add(new ProductVariantAttributeValue { ProductVariantId = Id, ProductAttributeValueId = id });
    }

    /// <summary>Stock of a variant that was never saved, recorded as an "Estoque inicial" movement.</summary>
    public StockMovement? SetInitialStock(decimal quantity, Guid userId, DateTime now)
    {
        if (quantity == 0)
            return null;

        var movement = StockMovement.InitialStock(this, quantity, userId, now);
        StockQuantity = quantity;
        return movement;
    }

    /// <summary>
    /// Friendly check before selling. The database repeats the stock check atomically,
    /// because another sale may take the stock after this one read it (RN-EST-002).
    /// </summary>
    public void EnsureCanSell(decimal quantity)
    {
        if (!IsSellable)
            throw new BusinessException($"'{DisplayName}' está inativo e não pode ser vendido.");
        if (StockQuantity < quantity)
            throw InsufficientStock(DisplayName, StockQuantity);
    }

    public static BusinessException InsufficientStock(string displayName, decimal available) =>
        new($"Estoque insuficiente para '{displayName}' — disponível: {Quantity.Format(available)}.");
}
