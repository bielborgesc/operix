using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class QuoteTests
{
    private static readonly DateTime Today = new(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc);

    private static Quote QuoteWith(params (decimal Quantity, decimal UnitPrice)[] items)
    {
        var quote = new Quote { Id = Guid.NewGuid(), Status = QuoteStatus.Draft };
        quote.ReplaceItems(items.Select(i =>
            QuoteItem.Create(QuoteItemType.Service, "Item", i.Quantity, i.UnitPrice)));
        return quote;
    }

    [Test]
    public void CalculateTotal_NoDiscount_ReturnsSubtotal()
    {
        var quote = QuoteWith((2, 50m), (1, 100m));

        Assert.That(quote.CalculateSubtotal(), Is.EqualTo(200m));
        Assert.That(quote.CalculateTotal(), Is.EqualTo(200m));
    }

    [Test]
    public void CalculateTotal_PercentageDiscount_RoundsToCents()
    {
        var quote = QuoteWith((1, 99.99m));
        quote.ApplyDiscount(10.5m, DiscountType.Percentage);

        // 99.99 * 10.5% = 10.49895 -> 10.50
        Assert.That(quote.CalculateDiscountValue(), Is.EqualTo(10.50m));
        Assert.That(quote.CalculateTotal(), Is.EqualTo(89.49m));
    }

    [Test]
    public void CalculateTotal_FixedDiscount_SubtractsValue()
    {
        var quote = QuoteWith((1, 300m));
        quote.ApplyDiscount(50m, DiscountType.Fixed);

        Assert.That(quote.CalculateTotal(), Is.EqualTo(250m));
    }

    [Test]
    public void ItemSubtotal_FractionalQuantity_RoundsToCents()
    {
        var item = QuoteItem.Create(QuoteItemType.Part, "Cabo", 1.333m, 10m);

        Assert.That(item.Subtotal, Is.EqualTo(13.33m));
    }

    [Test]
    public void CreateItem_QuantityWithMoreThanFourDecimals_Throws()
    {
        Assert.Throws<BusinessException>(() => QuoteItem.Create(QuoteItemType.Part, "Cabo", 1.00001m, 10m));
    }

    [Test]
    public void CreateItem_PriceWithFractionOfCent_Throws()
    {
        Assert.Throws<BusinessException>(() => QuoteItem.Create(QuoteItemType.Part, "Cabo", 1m, 20.005m));
    }

    [Test]
    public void ApplyDiscount_GreaterThanSubtotal_Throws()
    {
        var quote = QuoteWith((1, 100m));

        Assert.Throws<BusinessException>(() => quote.ApplyDiscount(100.01m, DiscountType.Fixed));
    }

    [Test]
    public void ApplyDiscount_PercentageAbove100_Throws()
    {
        var quote = QuoteWith((1, 100m));

        Assert.Throws<BusinessException>(() => quote.ApplyDiscount(100.5m, DiscountType.Percentage));
    }

    [Test]
    public void ApplyDiscount_Negative_Throws()
    {
        var quote = QuoteWith((1, 100m));

        Assert.Throws<BusinessException>(() => quote.ApplyDiscount(-1m, DiscountType.Fixed));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void CreateItem_NonPositiveQuantity_Throws(decimal quantity)
    {
        Assert.Throws<BusinessException>(() => QuoteItem.Create(QuoteItemType.Part, "Peça", quantity, 10m));
    }

    [Test]
    public void CreateItem_NegativePrice_Throws()
    {
        Assert.Throws<BusinessException>(() => QuoteItem.Create(QuoteItemType.Part, "Peça", 1m, -10m));
    }

    [Test]
    public void CreateItem_HugeValues_ThrowsBusinessExceptionInsteadOfOverflow()
    {
        Assert.Throws<BusinessException>(() =>
            QuoteItem.Create(QuoteItemType.Part, "Peça", 1_000_000m, 999_999_999m));
    }

    [Test]
    public void CreateItem_BlankDescription_Throws()
    {
        Assert.Throws<BusinessException>(() => QuoteItem.Create(QuoteItemType.Part, " ", 1m, 10m));
    }

    [Test]
    public void ReplaceItems_Empty_Throws()
    {
        var quote = new Quote();

        Assert.Throws<BusinessException>(() => quote.ReplaceItems([]));
    }

    [Test]
    public void SetPaymentTerms_Cash_ClearsInstallments()
    {
        var quote = new Quote();
        quote.SetPaymentTerms(PaymentType.Cash, 5);

        Assert.That(quote.InstallmentCount, Is.Null);
    }

    [Test]
    public void SetPaymentTerms_InstallmentWithoutCount_DefaultsToTwo()
    {
        var quote = new Quote();
        quote.SetPaymentTerms(PaymentType.Installment, null);

        Assert.That(quote.InstallmentCount, Is.EqualTo(2));
    }

    [TestCase(0)]
    [TestCase(13)]
    public void SetPaymentTerms_InstallmentOutOfRange_Throws(int count)
    {
        var quote = new Quote();

        Assert.Throws<BusinessException>(() => quote.SetPaymentTerms(PaymentType.Installment, count));
    }

    [Test]
    public void SetValidUntil_PastDate_Throws()
    {
        var quote = new Quote();

        Assert.Throws<BusinessException>(() => quote.SetValidUntil(Today.AddDays(-1), Today));
    }

    [Test]
    public void SetValidUntil_Today_IsAccepted()
    {
        var quote = new Quote();
        quote.SetValidUntil(Today, Today);

        Assert.That(quote.ValidUntil, Is.EqualTo(Today));
    }

    [TestCase(QuoteStatus.Draft, QuoteStatus.Sent)]
    [TestCase(QuoteStatus.Sent, QuoteStatus.Approved)]
    [TestCase(QuoteStatus.Sent, QuoteStatus.Rejected)]
    public void ChangeStatus_ValidTransition_Changes(QuoteStatus from, QuoteStatus to)
    {
        var quote = new Quote { Status = from, ValidUntil = Today };
        quote.ChangeStatus(to, Today);

        Assert.That(quote.Status, Is.EqualTo(to));
        Assert.That(quote.UpdatedAt, Is.EqualTo(Today));
    }

    [TestCase(QuoteStatus.Draft, QuoteStatus.Approved)]
    [TestCase(QuoteStatus.Approved, QuoteStatus.Rejected)]
    [TestCase(QuoteStatus.Rejected, QuoteStatus.Sent)]
    public void ChangeStatus_InvalidTransition_Throws(QuoteStatus from, QuoteStatus to)
    {
        var quote = new Quote { Status = from };

        Assert.Throws<BusinessException>(() => quote.ChangeStatus(to, Today));
    }

    [Test]
    public void ChangeStatus_ApproveExpiredQuote_Throws()
    {
        var quote = new Quote { Status = QuoteStatus.Sent, ValidUntil = Today.AddDays(-1) };

        Assert.Throws<BusinessException>(() => quote.ChangeStatus(QuoteStatus.Approved, Today));
    }

    [Test]
    public void EnsureEditable_Approved_Throws()
    {
        var quote = new Quote { Status = QuoteStatus.Approved };

        Assert.Throws<BusinessException>(() => quote.EnsureEditable());
    }

    [Test]
    public void FormatNumber_PadsToFourDigits()
    {
        Assert.That(Quote.FormatNumber(7), Is.EqualTo("ORC-0007"));
    }
}
