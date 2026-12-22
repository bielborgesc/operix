using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class ProductTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    private static Product NewProduct(decimal basePrice = 40m, bool isActive = true) =>
        Product.Create(CompanyId, null, "Camiseta", null, basePrice, null, isActive, Now);

    private static ProductVariant VariantWithStock(decimal stock, decimal? priceOverride = null)
    {
        var product = NewProduct();
        var variant = product.Variants.Single();
        variant.StockQuantity = stock;
        variant.PriceOverride = priceOverride;
        return variant;
    }

    [Test]
    public void Create_AddsOneImplicitVariantWithoutStock()
    {
        var product = Product.Create(CompanyId, null, "  Camiseta  ", "  ", 40m, 20m, true, Now);

        Assert.That(product.Name, Is.EqualTo("Camiseta"));
        Assert.That(product.Description, Is.Null);
        var variant = product.Variants.Single();
        Assert.That(variant.CompanyId, Is.EqualTo(CompanyId));
        Assert.That(variant.ProductId, Is.EqualTo(product.Id));
        Assert.That(variant.StockQuantity, Is.Zero);
        Assert.That(variant.IsActive, Is.True);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Create_BasePriceNotPositive_Throws(decimal basePrice)
    {
        Assert.Throws<BusinessException>(() => NewProduct(basePrice));
    }

    [Test]
    public void Create_BasePriceWithFractionOfCent_Throws()
    {
        Assert.Throws<BusinessException>(() => NewProduct(10.005m));
    }

    [Test]
    public void Create_CostPriceZero_Throws()
    {
        Assert.Throws<BusinessException>(() =>
            Product.Create(CompanyId, null, "Camiseta", null, 40m, 0m, true, Now));
    }

    [Test]
    public void Create_BlankName_Throws()
    {
        Assert.Throws<BusinessException>(() =>
            Product.Create(CompanyId, null, "   ", null, 40m, null, true, Now));
    }

    [Test]
    public void CreateVariant_TrimsSkuAndKeepsItOutOfTheProductUntilSaved()
    {
        var product = NewProduct();

        var variant = product.CreateVariant("  CAM-001 ", 45m, 2m, true);

        Assert.That(variant.SKU, Is.EqualTo("CAM-001"));
        Assert.That(product.CreateVariant(" cam-002 ", null, 0m, true).SKU, Is.EqualTo("CAM-002"));
        Assert.That(variant.CompanyId, Is.EqualTo(CompanyId));
        Assert.That(variant.StockQuantity, Is.Zero);
        Assert.That(product.Variants, Has.Count.EqualTo(1));
    }

    [Test]
    public void CreateVariant_NegativeMinStockAlert_Throws()
    {
        Assert.Throws<BusinessException>(() => NewProduct().CreateVariant(null, null, -1m, true));
    }

    [Test]
    public void CreateVariant_PriceOverrideZero_Throws()
    {
        Assert.Throws<BusinessException>(() => NewProduct().CreateVariant(null, 0m, 0m, true));
    }

    [Test]
    public void EnsureCanRemoveVariant_LastVariant_Throws()
    {
        var product = NewProduct();

        Assert.Throws<BusinessException>(() => product.EnsureCanRemoveVariant());
    }

    [Test]
    public void UnitPrice_UsesOverrideWhenSet()
    {
        Assert.That(VariantWithStock(1m).UnitPrice, Is.EqualTo(40m));
        Assert.That(VariantWithStock(1m, priceOverride: 35m).UnitPrice, Is.EqualTo(35m));
    }

    [Test]
    public void EnsureCanSell_NotEnoughStock_ThrowsWithAvailableQuantity()
    {
        var variant = VariantWithStock(1m);

        var error = Assert.Throws<BusinessException>(() => variant.EnsureCanSell(2m));
        Assert.That(error!.Message, Is.EqualTo("Estoque insuficiente para 'Camiseta' — disponível: 1."));
    }

    [Test]
    public void EnsureCanSell_InactiveProduct_Throws()
    {
        var variant = VariantWithStock(5m);
        variant.Product.IsActive = false;

        Assert.Throws<BusinessException>(() => variant.EnsureCanSell(1m));
    }

    [Test]
    public void EnsureCanSell_InactiveVariant_Throws()
    {
        var variant = VariantWithStock(5m);
        variant.IsActive = false;

        Assert.Throws<BusinessException>(() => variant.EnsureCanSell(1m));
    }

    [Test]
    public void ManualAdjustment_ReasonShorterThanFiveCharacters_Throws()
    {
        var variant = VariantWithStock(10m);

        Assert.Throws<BusinessException>(() =>
            StockMovement.ManualAdjustment(variant, StockMovementType.In, 5m, " abc ", UserId, Now));
    }

    [Test]
    public void ManualAdjustment_OutMoreThanStock_Throws()
    {
        var variant = VariantWithStock(3m);

        Assert.Throws<BusinessException>(() =>
            StockMovement.ManualAdjustment(variant, StockMovementType.Out, 4m, "Perda no estoque", UserId, Now));
    }

    [Test]
    public void ManualAdjustment_QuantityWithMoreThanThreeDecimals_Throws()
    {
        var variant = VariantWithStock(3m);

        Assert.Throws<BusinessException>(() =>
            StockMovement.ManualAdjustment(variant, StockMovementType.In, 0.0001m, "Recebimento", UserId, Now));
    }

    [Test]
    public void ManualAdjustment_Valid_KeepsTrimmedReasonAndCompany()
    {
        var variant = VariantWithStock(10m);

        var movement = StockMovement.ManualAdjustment(variant, StockMovementType.In, 5m, "  Recebimento de fornecedor ", UserId, Now);

        Assert.That(movement.Reason, Is.EqualTo("Recebimento de fornecedor"));
        Assert.That(movement.CompanyId, Is.EqualTo(CompanyId));
        Assert.That(movement.SourceSaleId, Is.Null);
        Assert.That(movement.SignedQuantity, Is.EqualTo(5m));
    }

    [Test]
    public void Correction_SameQuantity_ReturnsNull()
    {
        Assert.That(StockMovement.Correction(VariantWithStock(4m), 4m, UserId, Now), Is.Null);
    }

    [Test]
    public void Correction_LowerQuantity_IsAnOutMovementOfTheDifference()
    {
        var movement = StockMovement.Correction(VariantWithStock(10m), 7.5m, UserId, Now);

        Assert.That(movement!.Type, Is.EqualTo(StockMovementType.Out));
        Assert.That(movement.Quantity, Is.EqualTo(2.5m));
    }

    [Test]
    public void ReplaceableImplicitVariant_OnlyTheUntouchedVariantOfANewProduct()
    {
        var product = NewProduct();
        Assert.That(product.ReplaceableImplicitVariant(), Is.SameAs(product.Variants.Single()));

        product.Variants.Single().SKU = "X-1";
        Assert.That(product.ReplaceableImplicitVariant(), Is.Null);
    }

    [Test]
    public void ReplaceableImplicitVariant_WithStock_IsKept()
    {
        var product = NewProduct();
        product.Variants.Single().StockQuantity = 1m;

        Assert.That(product.ReplaceableImplicitVariant(), Is.Null);
    }

    [Test]
    public void ReplaceableImplicitVariant_ProductWithTwoVariants_IsNull()
    {
        var product = NewProduct();
        product.Variants.Add(product.CreateVariant("A", null, 0m, true));

        Assert.That(product.ReplaceableImplicitVariant(), Is.Null);
    }
}
