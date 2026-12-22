using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class SaleTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();

    private static ProductVariant Variant(decimal price, decimal stock, string name = "Camiseta")
    {
        var product = Product.Create(CompanyId, null, name, null, price, null, true, Now);
        var variant = product.Variants.Single();
        variant.StockQuantity = stock;
        return variant;
    }

    private static Sale NewSale(Guid? clientId = null) =>
        Sale.Start(CompanyId, SessionId, Guid.NewGuid(), clientId, Guid.NewGuid(), Now);

    [Test]
    public void FormatNumber_PadsToFourDigits()
    {
        Assert.That(Sale.FormatNumber(7), Is.EqualTo("VD-0007"));
        Assert.That(Sale.FormatNumber(12345), Is.EqualTo("VD-12345"));
    }

    [Test]
    public void AddItem_SnapshotsNamePriceAndRoundsSubtotalToCents()
    {
        var sale = NewSale();

        sale.AddItem(Variant(10.99m, 5m), 1.333m);

        var item = sale.Items.Single();
        Assert.That(item.ProductName, Is.EqualTo("Camiseta"));
        Assert.That(item.UnitPrice, Is.EqualTo(10.99m));
        // 1.333 x 10.99 = 14.64967
        Assert.That(item.Subtotal, Is.EqualTo(14.65m));
        Assert.That(sale.GrossAmount, Is.EqualTo(14.65m));
        Assert.That(sale.TotalAmount, Is.EqualTo(14.65m));
    }

    [Test]
    public void AddItem_SameVariantTwice_ChecksStockAgainstTheSum()
    {
        var sale = NewSale();
        var variant = Variant(10m, 3m);
        sale.AddItem(variant, 2m);

        Assert.Throws<BusinessException>(() => sale.AddItem(variant, 2m));
    }

    [Test]
    public void AddItem_ZeroQuantity_Throws()
    {
        Assert.Throws<BusinessException>(() => NewSale().AddItem(Variant(10m, 3m), 0m));
    }

    [Test]
    public void ApplyDiscount_UpToGrossAmount_ReducesTotal()
    {
        var sale = NewSale();
        sale.AddItem(Variant(100m, 1m), 1m);

        sale.ApplyDiscount(15m);

        Assert.That(sale.TotalAmount, Is.EqualTo(85m));
    }

    [Test]
    public void ApplyDiscount_EqualToGross_IsAllowed()
    {
        var sale = NewSale();
        sale.AddItem(Variant(50m, 1m), 1m);

        sale.ApplyDiscount(50m);

        Assert.That(sale.TotalAmount, Is.Zero);
    }

    [Test]
    public void ApplyDiscount_AboveGross_Throws()
    {
        var sale = NewSale();
        sale.AddItem(Variant(50m, 1m), 1m);

        var error = Assert.Throws<BusinessException>(() => sale.ApplyDiscount(60m));
        Assert.That(error!.Message, Is.EqualTo("Desconto não pode ser maior que o total."));
    }

    [Test]
    public void ApplyDiscount_FractionOfCent_Throws()
    {
        var sale = NewSale();
        sale.AddItem(Variant(50m, 1m), 1m);

        Assert.Throws<BusinessException>(() => sale.ApplyDiscount(1.001m));
    }

    [Test]
    public void AddPayment_FractionOfCent_Throws()
    {
        Assert.Throws<BusinessException>(() => NewSale().AddPayment(PaymentMethod.Pix, 10.005m));
    }

    [Test]
    public void AddPayment_Zero_Throws()
    {
        Assert.Throws<BusinessException>(() => NewSale().AddPayment(PaymentMethod.Pix, 0m));
    }

    [Test]
    public void Complete_MixedPaymentsMatchingTotal_CompletesWithNumber()
    {
        var sale = NewSale();
        sale.AddItem(Variant(40m, 3m), 2m);
        sale.AddPayment(PaymentMethod.Pix, 50m);
        sale.AddPayment(PaymentMethod.Cash, 30m);

        sale.Complete("VD-0001", Now);

        Assert.That(sale.Status, Is.EqualTo(SaleStatus.Completed));
        Assert.That(sale.Number, Is.EqualTo("VD-0001"));
        Assert.That(sale.ClosedAt, Is.EqualTo(Now));
    }

    [Test]
    public void Complete_PaymentsShortOfTotal_ThrowsWithMissingAmount()
    {
        var sale = NewSale();
        sale.AddItem(Variant(80m, 1m), 1m);
        sale.AddPayment(PaymentMethod.Pix, 70m);

        var error = Assert.Throws<BusinessException>(() => sale.Complete("VD-0001", Now));
        Assert.That(error!.Message, Is.EqualTo("Faltam R$ 10,00 para fechar o total."));
    }

    [Test]
    public void Complete_PaymentsOverTotalByOneCent_Throws()
    {
        var sale = NewSale();
        sale.AddItem(Variant(80m, 1m), 1m);
        sale.AddPayment(PaymentMethod.Pix, 80.01m);

        Assert.Throws<BusinessException>(() => sale.Complete("VD-0001", Now));
    }

    [Test]
    public void Complete_WithoutItems_Throws()
    {
        var sale = NewSale();
        sale.AddPayment(PaymentMethod.Pix, 10m);

        Assert.Throws<BusinessException>(() => sale.Complete("VD-0001", Now));
    }

    [Test]
    public void Complete_TotalZero_Throws()
    {
        var sale = NewSale();
        sale.AddItem(Variant(50m, 1m), 1m);
        sale.ApplyDiscount(50m);

        var error = Assert.Throws<BusinessException>(() => sale.Complete("VD-0001", Now));
        Assert.That(error!.Message, Is.EqualTo("A venda precisa ter valor."));
    }

    [Test]
    public void Complete_PositiveTotalWithoutPayments_Throws()
    {
        var sale = NewSale();
        sale.AddItem(Variant(50m, 1m), 1m);

        Assert.Throws<BusinessException>(() => sale.Complete("VD-0001", Now));
    }

    [Test]
    public void CreateReceivable_IsPaidSaleEntryWithConsumerFinalDescription()
    {
        var sale = NewSale();
        sale.AddItem(Variant(85m, 1m), 1m);
        sale.AddPayment(PaymentMethod.Cash, 85m);
        sale.Complete("VD-0003", Now);

        var entry = sale.CreateReceivable(null, Now);

        Assert.That(entry.Description, Is.EqualTo("Venda VD-0003 — Consumidor Final"));
        Assert.That(entry.Type, Is.EqualTo(FinancialEntryType.Receivable));
        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(entry.Origin, Is.EqualTo(FinancialEntryOrigin.Sale));
        Assert.That(entry.Amount, Is.EqualTo(85m));
        Assert.That(entry.PaidAt, Is.EqualTo(Now));
        Assert.That(entry.SaleId, Is.EqualTo(sale.Id));
        Assert.That(entry.CompanyId, Is.EqualTo(CompanyId));
    }

    [Test]
    public void CreateReceivable_WithClient_UsesClientName()
    {
        var clientId = Guid.NewGuid();
        var sale = NewSale(clientId);
        sale.AddItem(Variant(10m, 1m), 1m);
        sale.AddPayment(PaymentMethod.Cash, 10m);
        sale.Complete("VD-0004", Now);

        var entry = sale.CreateReceivable("Maria", Now);

        Assert.That(entry.Description, Is.EqualTo("Venda VD-0004 — Maria"));
        Assert.That(entry.ClientId, Is.EqualTo(clientId));
    }

    [Test]
    public void CreateStockMovements_OneOutMovementPerItem()
    {
        var sale = NewSale();
        sale.AddItem(Variant(10m, 5m), 2m);
        sale.AddItem(Variant(20m, 5m, "Boné"), 1m);
        sale.AddPayment(PaymentMethod.Cash, 40m);
        sale.Complete("VD-0005", Now);

        var movements = sale.CreateStockMovements(Now);

        Assert.That(movements, Has.Count.EqualTo(2));
        Assert.That(movements.All(m => m.Type == StockMovementType.Out && m.SourceSaleId == sale.Id), Is.True);
        Assert.That(movements.Select(m => m.Reason).Distinct().Single(), Is.EqualTo("Venda VD-0005"));
    }

    [Test]
    public void Cancel_CompletedSaleInTheOpenSession_Cancels()
    {
        var sale = NewSale();
        sale.Status = SaleStatus.Completed;

        sale.Cancel(SessionId);

        Assert.That(sale.Status, Is.EqualTo(SaleStatus.Cancelled));
    }

    [Test]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var sale = NewSale();
        sale.Status = SaleStatus.Cancelled;

        Assert.Throws<BusinessException>(() => sale.Cancel(SessionId));
    }

    [Test]
    public void Cancel_SessionAlreadyClosed_Throws()
    {
        var sale = NewSale();
        sale.Status = SaleStatus.Completed;

        Assert.Throws<BusinessException>(() => sale.Cancel(openSessionId: null));
        Assert.Throws<BusinessException>(() => sale.Cancel(Guid.NewGuid()));
    }

    [Test]
    public void CreateReturnMovements_OneInMovementPerItemNamingTheSale()
    {
        var sale = NewSale();
        sale.AddItem(Variant(10m, 5m), 2m);
        sale.AddItem(Variant(20m, 5m, "Boné"), 1.5m);
        sale.AddPayment(PaymentMethod.Cash, 50m);
        sale.Complete("VD-0009", Now);

        var movements = sale.CreateReturnMovements(Guid.NewGuid(), Now);

        Assert.That(movements.Select(m => m.Quantity), Is.EqualTo(new[] { 2m, 1.5m }));
        Assert.That(movements.All(m => m.Type == StockMovementType.In && m.SourceSaleId == sale.Id), Is.True);
        Assert.That(movements.Select(m => m.Reason).Distinct().Single(), Is.EqualTo("Cancelamento da venda VD-0009"));
    }
}
