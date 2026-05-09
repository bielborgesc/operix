using Moq;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ChangeServiceOrderStatusUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo = null!;
    private Mock<ICompanyMemberRepository> _memberRepo = null!;
    private Mock<IFinancialEntryRepository> _financialRepo = null!;
    private Mock<IQuoteRepository> _quoteRepo = null!;
    private ChangeServiceOrderStatusUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private ServiceOrder _order = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _financialRepo = new Mock<IFinancialEntryRepository>();
        _quoteRepo = new Mock<IQuoteRepository>();
        _sut = new ChangeServiceOrderStatusUseCase(_repo.Object, _memberRepo.Object, _financialRepo.Object, _quoteRepo.Object);

        _order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "OS-0001",
            ClientId = Guid.NewGuid(),
            Description = "Teste",
            Status = ServiceOrderStatus.Open,
            TotalValue = 100m,
            Services = [],
            Parts = [],
            StatusHistory = [],
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repo.Setup(r => r.GetByIdAsync(_order.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_order);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repo.Setup(r => r.UpdateStatusAsync(
                It.IsAny<Guid>(), It.IsAny<ServiceOrderStatus>(), It.IsAny<DateTime>(),
                It.IsAny<DateTime?>(), It.IsAny<ServiceOrderStatusHistory>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { Role = CompanyRole.Owner, Status = MemberStatus.Active });
        _financialRepo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _quoteRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Quote?)null);
    }

    [Test]
    public async Task ChangeStatus_ValidTransition_UpdatesStatus()
    {
        var result = await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ServiceOrderStatus.InProgress));
        _repo.Verify(r => r.UpdateStatusAsync(
            _order.Id, ServiceOrderStatus.InProgress,
            It.IsAny<DateTime>(), It.IsAny<DateTime?>(),
            It.IsAny<ServiceOrderStatusHistory>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ChangeStatus_Completed_SetsClosedAt()
    {
        var result = await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        Assert.That(result.ClosedAt, Is.Not.Null);
    }

    [Test]
    public async Task ChangeStatus_Completed_WithValue_CreatesFinancialEntry()
    {
        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        _financialRepo.Verify(r => r.AddAsync(
            It.Is<FinancialEntry>(e => e.Type == FinancialEntryType.Receivable && e.Amount == 100m),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ChangeStatus_Completed_ZeroValue_DoesNotCreateFinancialEntry()
    {
        _order.TotalValue = 0;

        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        _financialRepo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_CancelledOrder_ThrowsBusinessException()
    {
        _order.Status = ServiceOrderStatus.Cancelled;

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(
            _companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Open), CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("cancelada"));
    }

    [Test]
    public void ChangeStatus_TechnicianOnOtherOrder_ThrowsForbiddenException()
    {
        var techId = Guid.NewGuid();
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(techId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { Role = CompanyRole.Technician, Status = MemberStatus.Active });

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(
            _companyId, _order.Id, techId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None));
    }

    [Test]
    public async Task ChangeStatus_TechnicianOnOwnOrder_Succeeds()
    {
        _order.AssignedToId = _userId;
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { Role = CompanyRole.Technician, Status = MemberStatus.Active });

        var result = await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ServiceOrderStatus.InProgress));
    }

    [Test]
    public async Task ChangeStatus_AddsHistoryEntry()
    {
        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.WaitingParts), CancellationToken.None);

        _repo.Verify(r => r.UpdateStatusAsync(
            _order.Id, ServiceOrderStatus.WaitingParts,
            It.IsAny<DateTime>(), It.IsAny<DateTime?>(),
            It.Is<ServiceOrderStatusHistory>(h => h.Status == ServiceOrderStatus.WaitingParts),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ChangeStatus_NotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiceOrder?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(
            _companyId, Guid.NewGuid(), _userId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None));
    }

    // ── Testes de parcelamento ────────────────────────────────────────────────

    [Test]
    public async Task ChangeStatus_Completed_WithInstallmentQuote_CreatesNFinancialEntries()
    {
        var quoteId = Guid.NewGuid();
        _order.QuoteId = quoteId;
        _order.TotalValue = 300m;

        var quote = new Quote
        {
            Id = quoteId,
            CompanyId = _companyId,
            PaymentType = PaymentType.Installment,
            InstallmentCount = 3,
            ClientId = _order.ClientId,
            Number = "ORC-001",
            Description = "Orçamento parcelado",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ValidUntil = DateTime.UtcNow.AddDays(30),
        };

        _quoteRepo.Setup(r => r.GetByIdAsync(quoteId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quote);

        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        // Deve criar 3 lançamentos (um por parcela), não apenas 1
        _financialRepo.Verify(r => r.AddAsync(
            It.Is<FinancialEntry>(e => e.Type == FinancialEntryType.Receivable),
            It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Test]
    public async Task ChangeStatus_Completed_WithInstallmentQuote_EachEntryHasCorrectAmount()
    {
        var quoteId = Guid.NewGuid();
        _order.QuoteId = quoteId;
        _order.TotalValue = 300m;

        var quote = new Quote
        {
            Id = quoteId,
            CompanyId = _companyId,
            PaymentType = PaymentType.Installment,
            InstallmentCount = 3,
            ClientId = _order.ClientId,
            Number = "ORC-001",
            Description = "Orçamento parcelado",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ValidUntil = DateTime.UtcNow.AddDays(30),
        };

        _quoteRepo.Setup(r => r.GetByIdAsync(quoteId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quote);

        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        // Cada parcela deve ter 300/3 = 100
        _financialRepo.Verify(r => r.AddAsync(
            It.Is<FinancialEntry>(e => e.Amount == 100m),
            It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Test]
    public async Task ChangeStatus_Completed_WithInstallmentQuote_EntriesHaveSequentialDueDates()
    {
        var quoteId = Guid.NewGuid();
        _order.QuoteId = quoteId;
        _order.TotalValue = 300m;

        var quote = new Quote
        {
            Id = quoteId,
            CompanyId = _companyId,
            PaymentType = PaymentType.Installment,
            InstallmentCount = 3,
            ClientId = _order.ClientId,
            Number = "ORC-001",
            Description = "Orçamento parcelado",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ValidUntil = DateTime.UtcNow.AddDays(30),
        };

        _quoteRepo.Setup(r => r.GetByIdAsync(quoteId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quote);

        var capturedEntries = new List<FinancialEntry>();
        _financialRepo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => capturedEntries.Add(e))
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow.Date;
        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        Assert.That(capturedEntries, Has.Count.EqualTo(3));

        // Parcela i deve ter DueDate = hoje + 30*i dias (i=1,2,3)
        for (int i = 0; i < 3; i++)
        {
            var expectedDue = before.AddDays(30 * (i + 1));
            Assert.That(capturedEntries[i].DueDate, Is.EqualTo(expectedDue));
        }
    }

    [Test]
    public async Task ChangeStatus_Completed_WithInstallmentQuote_EntriesHaveInstallmentNumbers()
    {
        var quoteId = Guid.NewGuid();
        _order.QuoteId = quoteId;
        _order.TotalValue = 300m;

        var quote = new Quote
        {
            Id = quoteId,
            CompanyId = _companyId,
            PaymentType = PaymentType.Installment,
            InstallmentCount = 3,
            ClientId = _order.ClientId,
            Number = "ORC-001",
            Description = "Orçamento parcelado",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ValidUntil = DateTime.UtcNow.AddDays(30),
        };

        _quoteRepo.Setup(r => r.GetByIdAsync(quoteId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quote);

        var capturedEntries = new List<FinancialEntry>();
        _financialRepo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => capturedEntries.Add(e))
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        Assert.That(capturedEntries[0].InstallmentNumber, Is.EqualTo(1));
        Assert.That(capturedEntries[1].InstallmentNumber, Is.EqualTo(2));
        Assert.That(capturedEntries[2].InstallmentNumber, Is.EqualTo(3));

        Assert.That(capturedEntries[0].TotalInstallments, Is.EqualTo(3));
        Assert.That(capturedEntries[1].TotalInstallments, Is.EqualTo(3));
        Assert.That(capturedEntries[2].TotalInstallments, Is.EqualTo(3));
    }

    [Test]
    public async Task ChangeStatus_Completed_WithCashQuote_CreatesOneFinancialEntry()
    {
        var quoteId = Guid.NewGuid();
        _order.QuoteId = quoteId;
        _order.TotalValue = 300m;

        var quote = new Quote
        {
            Id = quoteId,
            CompanyId = _companyId,
            PaymentType = PaymentType.Cash,
            InstallmentCount = null,
            ClientId = _order.ClientId,
            Number = "ORC-002",
            Description = "Orçamento à vista",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ValidUntil = DateTime.UtcNow.AddDays(30),
        };

        _quoteRepo.Setup(r => r.GetByIdAsync(quoteId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quote);

        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        // À vista: cria apenas 1 lançamento com o valor total
        _financialRepo.Verify(r => r.AddAsync(
            It.Is<FinancialEntry>(e =>
                e.Amount == 300m &&
                e.Type == FinancialEntryType.Receivable &&
                e.InstallmentNumber == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
