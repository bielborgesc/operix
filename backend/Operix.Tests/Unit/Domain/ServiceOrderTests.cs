using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class ServiceOrderTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc);
    private readonly Guid _userId = Guid.NewGuid();

    private static ServiceOrder OrderWithTotal(decimal total, ServiceOrderStatus status = ServiceOrderStatus.InProgress)
    {
        var order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            ClientId = Guid.NewGuid(),
            Number = "OS-0001",
            Status = status,
            Client = new Client { Name = "Maria" }
        };
        order.ReplaceItems([ServiceOrderService.Create("Serviço", total)], []);
        return order;
    }

    [TestCase(ServiceOrderStatus.Open, ServiceOrderStatus.InProgress)]
    [TestCase(ServiceOrderStatus.Open, ServiceOrderStatus.Cancelled)]
    [TestCase(ServiceOrderStatus.InProgress, ServiceOrderStatus.WaitingParts)]
    [TestCase(ServiceOrderStatus.InProgress, ServiceOrderStatus.Completed)]
    [TestCase(ServiceOrderStatus.InProgress, ServiceOrderStatus.Cancelled)]
    [TestCase(ServiceOrderStatus.WaitingParts, ServiceOrderStatus.InProgress)]
    [TestCase(ServiceOrderStatus.WaitingParts, ServiceOrderStatus.Cancelled)]
    public void ChangeStatus_AllowedTransition_ChangesAndRecordsHistory(ServiceOrderStatus from, ServiceOrderStatus to)
    {
        var order = OrderWithTotal(100m, from);

        var history = order.ChangeStatus(to, _userId, Now);

        Assert.That(order.Status, Is.EqualTo(to));
        Assert.That(order.UpdatedAt, Is.EqualTo(Now));
        Assert.That(history.Status, Is.EqualTo(to));
        Assert.That(history.ChangedById, Is.EqualTo(_userId));
        Assert.That(history.ServiceOrderId, Is.EqualTo(order.Id));
    }

    [TestCase(ServiceOrderStatus.Completed, ServiceOrderStatus.InProgress)]
    [TestCase(ServiceOrderStatus.Completed, ServiceOrderStatus.Completed)]
    [TestCase(ServiceOrderStatus.Completed, ServiceOrderStatus.Cancelled)]
    [TestCase(ServiceOrderStatus.Cancelled, ServiceOrderStatus.Open)]
    [TestCase(ServiceOrderStatus.Open, ServiceOrderStatus.Completed)]
    [TestCase(ServiceOrderStatus.Open, ServiceOrderStatus.Open)]
    public void ChangeStatus_ForbiddenTransition_Throws(ServiceOrderStatus from, ServiceOrderStatus to)
    {
        var order = OrderWithTotal(100m, from);

        Assert.Throws<BusinessException>(() => order.ChangeStatus(to, _userId, Now));
    }

    [Test]
    public void ChangeStatus_Completed_SetsClosedAt()
    {
        var order = OrderWithTotal(100m);

        order.ChangeStatus(ServiceOrderStatus.Completed, _userId, Now);

        Assert.That(order.ClosedAt, Is.EqualTo(Now));
    }

    [Test]
    public void ReplaceItems_SumsServicesAndParts()
    {
        var order = new ServiceOrder();

        order.ReplaceItems(
            [ServiceOrderService.Create("Mão de obra", 80m)],
            [ServiceOrderPart.Create("Tela", 120.50m)]);

        Assert.That(order.TotalValue, Is.EqualTo(200.50m));
    }

    [Test]
    public void ReplaceItems_KeepsDiscountFromQuote()
    {
        var order = new ServiceOrder();
        order.ReplaceItems([ServiceOrderService.Create("Serviço", 300m)], []);
        order.ApplyDiscount(50m);

        order.ReplaceItems([ServiceOrderService.Create("Serviço", 400m)], []);

        Assert.That(order.TotalValue, Is.EqualTo(350m));
    }

    [Test]
    public void ApplyDiscount_LargerThanItems_TotalIsZero()
    {
        var order = new ServiceOrder();
        order.ReplaceItems([ServiceOrderService.Create("Serviço", 30m)], []);
        order.ApplyDiscount(50m);

        Assert.That(order.TotalValue, Is.EqualTo(0m));
    }

    [Test]
    public void CreateService_NegativePrice_Throws()
    {
        Assert.Throws<BusinessException>(() => ServiceOrderService.Create("Serviço", -1m));
    }

    [Test]
    public void CreatePart_BlankDescription_Throws()
    {
        Assert.Throws<BusinessException>(() => ServiceOrderPart.Create("", 1m));
    }

    [TestCase(ServiceOrderStatus.Completed)]
    [TestCase(ServiceOrderStatus.Cancelled)]
    public void EnsureEditable_Finished_Throws(ServiceOrderStatus status)
    {
        var order = new ServiceOrder { Status = status };

        Assert.Throws<BusinessException>(() => order.EnsureEditable());
    }

    [Test]
    public void CreateReceivables_CashOrder_CreatesSingleEntryDueToday()
    {
        var order = OrderWithTotal(150m);
        order.ChangeStatus(ServiceOrderStatus.Completed, _userId, Now);

        var entries = order.CreateReceivables(null, Now);

        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Amount, Is.EqualTo(150m));
        Assert.That(entries[0].DueDate, Is.EqualTo(Now.Date));
        Assert.That(entries[0].ServiceOrderId, Is.EqualTo(order.Id));
        Assert.That(entries[0].CompanyId, Is.EqualTo(order.CompanyId));
        Assert.That(entries[0].Origin, Is.EqualTo(FinancialEntryOrigin.ServiceOrder));
    }

    [Test]
    public void CreateReceivables_InstallmentQuote_SplitsWithoutLosingCents()
    {
        var order = OrderWithTotal(100m);
        order.ChangeStatus(ServiceOrderStatus.Completed, _userId, Now);
        var quote = new Quote { Id = Guid.NewGuid(), PaymentType = PaymentType.Installment, InstallmentCount = 3 };

        var entries = order.CreateReceivables(quote, Now);

        Assert.That(entries.Select(e => e.Amount), Is.EqualTo(new[] { 33.33m, 33.33m, 33.34m }));
        Assert.That(entries.Select(e => e.InstallmentNumber), Is.EqualTo(new int?[] { 1, 2, 3 }));
        Assert.That(entries.All(e => e.TotalInstallments == 3 && e.QuoteId == quote.Id), Is.True);
        Assert.That(entries[2].DueDate, Is.EqualTo(Now.Date.AddDays(90)));
    }

    [Test]
    public void CreateReceivables_ZeroTotal_ReturnsNothing()
    {
        var order = OrderWithTotal(0m);
        order.ChangeStatus(ServiceOrderStatus.Completed, _userId, Now);

        Assert.That(order.CreateReceivables(null, Now), Is.Empty);
    }

    [Test]
    public void CreateReceivables_NotCompleted_Throws()
    {
        var order = OrderWithTotal(100m);

        Assert.Throws<InvalidOperationException>(() => order.CreateReceivables(null, Now));
    }

    [Test]
    public void FormatNumber_PadsToFourDigits()
    {
        Assert.That(ServiceOrder.FormatNumber(12), Is.EqualTo("OS-0012"));
    }
}
