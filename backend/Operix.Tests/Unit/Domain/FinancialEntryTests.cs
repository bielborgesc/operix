using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class FinancialEntryTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc);

    private static FinancialEntry Entry(decimal amount = 300m, FinancialEntryStatus status = FinancialEntryStatus.Open) => new()
    {
        Id = Guid.NewGuid(),
        CompanyId = Guid.NewGuid(),
        Type = FinancialEntryType.Receivable,
        Description = "Serviço",
        Amount = amount,
        DueDate = Now.Date,
        Category = "Serviços",
        Status = status
    };

    [Test]
    public void Pay_WithoutAmount_PaysInFull()
    {
        var entry = Entry();

        var remainder = entry.Pay(null, Now);

        Assert.That(remainder, Is.Null);
        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(entry.PaidAt, Is.EqualTo(Now));
        Assert.That(entry.SettledAmount, Is.EqualTo(300m));
    }

    [Test]
    public void Pay_ExactAmount_PaysInFull()
    {
        var entry = Entry();

        var remainder = entry.Pay(300m, Now);

        Assert.That(remainder, Is.Null);
        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Paid));
    }

    [Test]
    public void Pay_OverdueEntry_IsAllowed()
    {
        var entry = Entry(status: FinancialEntryStatus.Overdue);

        entry.Pay(null, Now);

        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Paid));
    }

    [Test]
    public void Pay_PartialAmount_CreatesRemainderEntry()
    {
        var entry = Entry();

        var remainder = entry.Pay(100m, Now);

        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.PartiallyPaid));
        Assert.That(entry.PaidAmount, Is.EqualTo(100m));
        Assert.That(entry.SettledAmount, Is.EqualTo(100m));
        Assert.That(remainder, Is.Not.Null);
        Assert.That(remainder!.Amount, Is.EqualTo(200m));
        Assert.That(remainder.ParentEntryId, Is.EqualTo(entry.Id));
        Assert.That(remainder.Status, Is.EqualTo(FinancialEntryStatus.Open));
        Assert.That(remainder.CompanyId, Is.EqualTo(entry.CompanyId));
    }

    [Test]
    public void Pay_PartialOfRemainder_KeepsOriginalParent()
    {
        var parentId = Guid.NewGuid();
        var entry = Entry();
        entry.ParentEntryId = parentId;

        var remainder = entry.Pay(100m, Now);

        Assert.That(remainder!.ParentEntryId, Is.EqualTo(parentId));
    }

    [Test]
    public void Pay_MoreThanBalance_Throws()
    {
        var entry = Entry();

        Assert.Throws<BusinessException>(() => entry.Pay(300.01m, Now));
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void Pay_NonPositiveAmount_Throws(decimal amount)
    {
        var entry = Entry();

        Assert.Throws<BusinessException>(() => entry.Pay(amount, Now));
    }

    [TestCase(FinancialEntryStatus.Paid)]
    [TestCase(FinancialEntryStatus.PartiallyPaid)]
    public void Pay_AlreadySettled_Throws(FinancialEntryStatus status)
    {
        var entry = Entry(status: status);

        Assert.Throws<BusinessException>(() => entry.Pay(null, Now));
    }

    [TestCase(FinancialEntryStatus.Paid)]
    [TestCase(FinancialEntryStatus.PartiallyPaid)]
    public void EnsureEditable_Settled_Throws(FinancialEntryStatus status)
    {
        Assert.Throws<BusinessException>(() => Entry(status: status).EnsureEditable());
    }

    [Test]
    public void StatusForDueDate_PastDate_IsOverdue()
    {
        Assert.That(FinancialEntry.StatusForDueDate(Now.Date.AddDays(-1), Now.Date), Is.EqualTo(FinancialEntryStatus.Overdue));
        Assert.That(FinancialEntry.StatusForDueDate(Now.Date, Now.Date), Is.EqualTo(FinancialEntryStatus.Open));
    }

    [Test]
    public void Pay_AmountWithFractionOfCent_ThrowsInsteadOfRounding()
    {
        var entry = new FinancialEntry { Amount = 100m, Status = FinancialEntryStatus.Open, DueDate = new DateTime(2026, 12, 1) };

        Assert.Throws<BusinessException>(() => entry.Pay(10.005m, new DateTime(2026, 12, 1)));
        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Open));
    }

    [TestCase("1999-12-31")]
    [TestCase("2036-12-22")]
    public void EnsureValidDueDate_OutsideAcceptedRange_Throws(string dueDate)
    {
        var today = new DateTime(2026, 12, 21);

        Assert.Throws<BusinessException>(() => FinancialEntry.EnsureValidDueDate(DateTime.Parse(dueDate), today));
    }

    [TestCase("2000-01-01")]
    [TestCase("2036-12-21")]
    public void EnsureValidDueDate_AtTheLimits_DoesNotThrow(string dueDate)
    {
        var today = new DateTime(2026, 12, 21);

        Assert.DoesNotThrow(() => FinancialEntry.EnsureValidDueDate(DateTime.Parse(dueDate), today));
    }

    [Test]
    public void CancelSaleReceivable_KeepsTheEntryAsCancelledOutOfTheTotals()
    {
        var entry = new FinancialEntry { Status = FinancialEntryStatus.Paid, Amount = 80m, PaidAt = new DateTime(2026, 12, 21), Origin = FinancialEntryOrigin.Sale };

        entry.CancelSaleReceivable("VD-0001", new DateTime(2026, 12, 22, 7, 0, 0));

        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Cancelled));
        Assert.That(entry.SettledAmount, Is.Zero);
        Assert.That(entry.Amount, Is.EqualTo(80m));
        Assert.That(entry.Notes, Is.EqualTo("Venda VD-0001 cancelada em 22/12/2026 07:00."));
    }

    [Test]
    public void CancelledEntry_CannotBePaidEditedOrDeleted()
    {
        var entry = new FinancialEntry { Status = FinancialEntryStatus.Cancelled, Amount = 80m };

        Assert.Throws<BusinessException>(() => entry.EnsureEditable());
        Assert.Throws<BusinessException>(() => entry.Pay(null, DateTime.UtcNow));
    }
}
