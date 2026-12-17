using Moq;
using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ChangeServiceOrderStatusUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo = null!;
    private Mock<IFinancialEntryRepository> _financialRepo = null!;
    private Mock<IQuoteRepository> _quoteRepo = null!;
    private ChangeServiceOrderStatusUseCase _sut = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyRequester _owner = null!;
    private ServiceOrder _order = null!;
    private List<FinancialEntry> _receivables = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _financialRepo = new Mock<IFinancialEntryRepository>();
        _quoteRepo = new Mock<IQuoteRepository>();
        _sut = new ChangeServiceOrderStatusUseCase(_repo.Object, _financialRepo.Object, _quoteRepo.Object, new ImmediateUnitOfWork());

        _owner = ServiceOrderTestData.Requester(_companyId);
        _order = ServiceOrderTestData.Order(_companyId);
        _receivables = [];

        _repo.Setup(r => r.GetByIdAsync(_order.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_order);
        _repo.Setup(r => r.TryUpdateStatusAsync(_order, ServiceOrderStatus.InProgress, It.IsAny<ServiceOrderStatusHistory>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _financialRepo.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<FinancialEntry>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<FinancialEntry>, CancellationToken>((entries, _) => _receivables.AddRange(entries));
    }

    [Test]
    public async Task Complete_CreatesReceivableAndRecordsWhoChanged()
    {
        ServiceOrderStatusHistory? history = null;
        _repo.Setup(r => r.TryUpdateStatusAsync(_order, ServiceOrderStatus.InProgress, It.IsAny<ServiceOrderStatusHistory>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, ServiceOrderStatus, ServiceOrderStatusHistory, CancellationToken>((_, _, h, _) => history = h)
            .ReturnsAsync(true);

        await _sut.ExecuteAsync(_owner, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.Completed));

        Assert.That(_receivables.Single().Amount, Is.EqualTo(100m));
        Assert.That(history!.ChangedById, Is.EqualTo(_owner.UserId));
    }

    [Test]
    public async Task Complete_FromInstallmentQuote_SplitsWithoutLosingCents()
    {
        var quote = new Quote { Id = Guid.NewGuid(), PaymentType = PaymentType.Installment, InstallmentCount = 3 };
        _order.QuoteId = quote.Id;
        _quoteRepo.Setup(r => r.GetByIdAsync(quote.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(quote);

        await _sut.ExecuteAsync(_owner, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.Completed));

        Assert.That(_receivables.Select(e => e.Amount), Is.EqualTo(new[] { 33.33m, 33.33m, 33.34m }));
    }

    [Test]
    public void CompleteTwice_SecondRequestLosesTheRace_ThrowsConflictWithoutReceivables()
    {
        _repo.Setup(r => r.TryUpdateStatusAsync(_order, ServiceOrderStatus.InProgress, It.IsAny<ServiceOrderStatusHistory>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Assert.ThrowsAsync<ConflictException>(() => _sut.ExecuteAsync(_owner, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.Completed)));
        Assert.That(_receivables, Is.Empty);
    }

    [Test]
    public void ReopenCompletedOrder_Throws()
    {
        _order.Status = ServiceOrderStatus.Completed;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_owner, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.InProgress)));
        Assert.That(_receivables, Is.Empty);
    }

    [Test]
    public async Task Cancel_DoesNotCreateReceivables()
    {
        await _sut.ExecuteAsync(_owner, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.Cancelled));

        Assert.That(_receivables, Is.Empty);
    }

    [Test]
    public void Technician_OrderAssignedToSomeoneElse_ThrowsNotFound()
    {
        var technician = ServiceOrderTestData.Requester(_companyId, CompanyRole.Technician);
        _order.AssignedToId = Guid.NewGuid();

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(technician, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.Completed)));
    }

    [Test]
    public async Task Technician_OwnOrder_CanChangeStatus()
    {
        var technician = ServiceOrderTestData.Requester(_companyId, CompanyRole.Technician);
        _order.AssignedToId = technician.UserId;

        await _sut.ExecuteAsync(technician, _order.Id, new ChangeStatusRequest(ServiceOrderStatus.WaitingParts));

        Assert.That(_order.Status, Is.EqualTo(ServiceOrderStatus.WaitingParts));
    }
}
