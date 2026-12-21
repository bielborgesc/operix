using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class CashRegisterSessionTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid UserId = Guid.NewGuid();

    private static CashRegisterSession OpenSession(decimal openingAmount = 100m) =>
        CashRegisterSession.Open(Guid.NewGuid(), UserId, openingAmount, Now);

    private static void AddSale(CashRegisterSession session, SaleStatus status, params (PaymentMethod Method, decimal Amount)[] payments)
    {
        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            Status = status,
            TotalAmount = payments.Sum(p => p.Amount)
        };
        foreach (var (method, amount) in payments)
            sale.Payments.Add(new SalePayment { Id = Guid.NewGuid(), Method = method, Amount = amount });
        session.Sales.Add(sale);
    }

    [Test]
    public void Open_RecordsOpeningMovement()
    {
        var session = OpenSession(150m);

        Assert.That(session.Status, Is.EqualTo(CashRegisterStatus.Open));
        var movement = session.Movements.Single();
        Assert.That(movement.Type, Is.EqualTo(CashRegisterMovementType.Opening));
        Assert.That(movement.Amount, Is.EqualTo(150m));
        Assert.That(movement.SessionId, Is.EqualTo(session.Id));
    }

    [Test]
    public void Open_FractionOfCent_Throws()
    {
        Assert.Throws<BusinessException>(() => OpenSession(10.001m));
    }

    [Test]
    public void Open_Negative_Throws()
    {
        Assert.Throws<BusinessException>(() => OpenSession(-1m));
    }

    [Test]
    public void CashBalance_CountsOnlyCashOfCompletedSalesAndMovements()
    {
        var session = OpenSession(100m);
        AddSale(session, SaleStatus.Completed, (PaymentMethod.Cash, 30m), (PaymentMethod.Pix, 50m));
        AddSale(session, SaleStatus.Cancelled, (PaymentMethod.Cash, 999m));
        session.RegisterMovement(CashRegisterMovementType.Deposit, 20m, null, UserId, Now);
        session.RegisterMovement(CashRegisterMovementType.Withdrawal, 40m, "Banco", UserId, Now);

        Assert.That(session.CashBalance, Is.EqualTo(110m));
    }

    [Test]
    public void RegisterMovement_WithdrawalAboveCashBalance_Throws()
    {
        var session = OpenSession(30m);

        var error = Assert.Throws<BusinessException>(() =>
            session.RegisterMovement(CashRegisterMovementType.Withdrawal, 50m, null, UserId, Now));
        Assert.That(error!.Message, Does.StartWith("Saldo insuficiente para sangria"));
    }

    [Test]
    public void RegisterMovement_WithdrawalOfWholeBalance_IsAllowed()
    {
        var session = OpenSession(30m);

        session.RegisterMovement(CashRegisterMovementType.Withdrawal, 30m, null, UserId, Now);

        Assert.That(session.CashBalance, Is.Zero);
    }

    [TestCase(CashRegisterMovementType.Opening)]
    [TestCase(CashRegisterMovementType.Closing)]
    public void RegisterMovement_OpeningOrClosingType_Throws(CashRegisterMovementType type)
    {
        Assert.Throws<BusinessException>(() => OpenSession().RegisterMovement(type, 10m, null, UserId, Now));
    }

    [Test]
    public void RegisterMovement_ZeroAmount_Throws()
    {
        Assert.Throws<BusinessException>(() =>
            OpenSession().RegisterMovement(CashRegisterMovementType.Deposit, 0m, null, UserId, Now));
    }

    [Test]
    public void RegisterMovement_ClosedSession_Throws()
    {
        var session = OpenSession();
        session.Close(UserId, 100m, Now);

        Assert.Throws<BusinessException>(() =>
            session.RegisterMovement(CashRegisterMovementType.Deposit, 10m, null, UserId, Now));
    }

    [Test]
    public void Close_RecordsDeclaredAmountAndClosingMovement()
    {
        var session = OpenSession();

        var movement = session.Close(UserId, 95.5m, Now);

        Assert.That(session.Status, Is.EqualTo(CashRegisterStatus.Closed));
        Assert.That(session.ClosingAmount, Is.EqualTo(95.5m));
        Assert.That(session.ClosedByUserId, Is.EqualTo(UserId));
        Assert.That(session.ClosedAt, Is.EqualTo(Now));
        Assert.That(movement.Type, Is.EqualTo(CashRegisterMovementType.Closing));
    }

    [Test]
    public void Close_Twice_Throws()
    {
        var session = OpenSession();
        session.Close(UserId, 100m, Now);

        Assert.Throws<BusinessException>(() => session.Close(UserId, 100m, Now));
    }

    [Test]
    public void Summarize_GroupsByMethodAndComparesDeclaredWithExpected()
    {
        var session = OpenSession(100m);
        AddSale(session, SaleStatus.Completed, (PaymentMethod.Cash, 50m), (PaymentMethod.Pix, 25m));
        AddSale(session, SaleStatus.Completed, (PaymentMethod.CreditCard, 10m), (PaymentMethod.DebitCard, 5m));
        AddSale(session, SaleStatus.Cancelled, (PaymentMethod.Cash, 70m));
        session.RegisterMovement(CashRegisterMovementType.Deposit, 20m, null, UserId, Now);
        session.RegisterMovement(CashRegisterMovementType.Withdrawal, 30m, null, UserId, Now);
        session.Close(UserId, 135m, Now);

        var summary = session.Summarize();

        Assert.That(summary.TotalSales, Is.EqualTo(90m));
        Assert.That(summary.SaleCount, Is.EqualTo(2));
        Assert.That(summary.TotalByCash, Is.EqualTo(50m));
        Assert.That(summary.TotalByCard, Is.EqualTo(15m));
        Assert.That(summary.TotalByPix, Is.EqualTo(25m));
        Assert.That(summary.TotalDeposits, Is.EqualTo(20m));
        Assert.That(summary.TotalWithdrawals, Is.EqualTo(30m));
        Assert.That(summary.ExpectedCashBalance, Is.EqualTo(140m));
        Assert.That(summary.DeclaredClosingAmount, Is.EqualTo(135m));
        Assert.That(summary.Difference, Is.EqualTo(-5m));
    }

    [Test]
    public void Summarize_OpenSession_HasNoDifference()
    {
        var summary = OpenSession(100m).Summarize();

        Assert.That(summary.ExpectedCashBalance, Is.EqualTo(100m));
        Assert.That(summary.DeclaredClosingAmount, Is.Null);
        Assert.That(summary.Difference, Is.Null);
    }
}
