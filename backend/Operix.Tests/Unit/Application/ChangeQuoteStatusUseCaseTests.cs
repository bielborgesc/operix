using Moq;
using Operix.Application.Common;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Quotes;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ChangeQuoteStatusUseCaseTests
{
    private Mock<IQuoteRepository> _repo = null!;
    private Mock<IServiceOrderRepository> _soRepo = null!;
    private Mock<ICompanyRepository> _companyRepo = null!;
    private Mock<ICompanySettingsRepository> _settingsRepo = null!;
    private ChangeQuoteStatusUseCase _sut = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyRequester _approver = null!;
    private Quote _quote = null!;
    private ServiceOrder? _createdOrder;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IQuoteRepository>();
        _soRepo = new Mock<IServiceOrderRepository>();
        _companyRepo = new Mock<ICompanyRepository>();
        _settingsRepo = new Mock<ICompanySettingsRepository>();
        _createdOrder = null;
        _approver = ServiceOrderTestData.Requester(_companyId);

        _quote = new Quote
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "ORC-0001",
            ClientId = Guid.NewGuid(),
            ResponsibleId = Guid.NewGuid(),
            Description = "Manutenção",
            Status = QuoteStatus.Sent,
            ValidUntil = DateTime.UtcNow.Date.AddDays(7)
        };
        _quote.ReplaceItems([
            QuoteItem.Create(QuoteItemType.Service, "Mão de obra", 1, 200m),
            QuoteItem.Create(QuoteItemType.Part, "Peça", 1, 100m)]);
        _quote.ApplyDiscount(50m, DiscountType.Fixed);

        _repo.Setup(r => r.GetByIdAsync(_quote.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_quote);
        _repo.Setup(r => r.TryUpdateStatusAsync(_quote, QuoteStatus.Sent, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _companyRepo.Setup(r => r.NextServiceOrderNumberAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(12);
        _soRepo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, CancellationToken>((o, _) => _createdOrder = o);

        _sut = new ChangeQuoteStatusUseCase(_repo.Object, _soRepo.Object, _companyRepo.Object, _settingsRepo.Object, new ImmediateUnitOfWork());
    }

    private void EnableAutoCreateOrder() =>
        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteAutoCreateOrder = true });

    [Test]
    public async Task Approve_WithAutoCreate_PersistsLinkToNewOrderInTheConditionalUpdate()
    {
        EnableAutoCreateOrder();
        Guid? savedServiceOrderId = null;
        _repo.Setup(r => r.TryUpdateStatusAsync(_quote, QuoteStatus.Sent, It.IsAny<CancellationToken>()))
            .Callback<Quote, QuoteStatus, CancellationToken>((q, _, _) => savedServiceOrderId = q.ServiceOrderId)
            .ReturnsAsync(true);

        var result = await _sut.ExecuteAsync(_approver, _quote.Id, new ChangeQuoteStatusRequest(QuoteStatus.Approved));

        Assert.That(savedServiceOrderId, Is.EqualTo(_createdOrder!.Id));
        Assert.That(result.ServiceOrderId, Is.EqualTo(_createdOrder.Id));
    }

    [Test]
    public async Task Approve_WithAutoCreate_OrderCarriesDiscountNumberAndApprover()
    {
        EnableAutoCreateOrder();

        await _sut.ExecuteAsync(_approver, _quote.Id, new ChangeQuoteStatusRequest(QuoteStatus.Approved));

        Assert.That(_createdOrder!.Number, Is.EqualTo("OS-0012"));
        Assert.That(_createdOrder.TotalValue, Is.EqualTo(250m));
        Assert.That(_createdOrder.DiscountAmount, Is.EqualTo(50m));
        Assert.That(_createdOrder.Services.Single().Price, Is.EqualTo(200m));
        Assert.That(_createdOrder.Parts.Single().Value, Is.EqualTo(100m));
        Assert.That(_createdOrder.StatusHistory.Single().ChangedById, Is.EqualTo(_approver.UserId));
    }

    [Test]
    public async Task Approve_WithoutAutoCreate_CreatesNoOrder()
    {
        await _sut.ExecuteAsync(_approver, _quote.Id, new ChangeQuoteStatusRequest(QuoteStatus.Approved));

        Assert.That(_createdOrder, Is.Null);
    }

    [Test]
    public void Approve_ConcurrentChange_ThrowsConflict()
    {
        _repo.Setup(r => r.TryUpdateStatusAsync(_quote, QuoteStatus.Sent, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.ThrowsAsync<ConflictException>(() => _sut.ExecuteAsync(_approver, _quote.Id, new ChangeQuoteStatusRequest(QuoteStatus.Approved)));
    }

    [Test]
    public void Approve_ExpiredQuote_Throws()
    {
        _quote.ValidUntil = DateTime.UtcNow.Date.AddDays(-1);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_approver, _quote.Id, new ChangeQuoteStatusRequest(QuoteStatus.Approved)));
    }

    [Test]
    public void ChangeApprovedQuote_Throws()
    {
        _quote.Status = QuoteStatus.Approved;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_approver, _quote.Id, new ChangeQuoteStatusRequest(QuoteStatus.Rejected)));
    }

    [Test]
    public void ChangeStatus_NotFound_Throws()
    {
        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_approver, Guid.NewGuid(), new ChangeQuoteStatusRequest(QuoteStatus.Sent)));
    }
}
