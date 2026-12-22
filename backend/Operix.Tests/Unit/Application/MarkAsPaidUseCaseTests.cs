using Moq;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Financial;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class MarkAsPaidUseCaseTests
{
    private Mock<IFinancialEntryRepository> _repo = null!;
    private ImmediateUnitOfWork _unitOfWork = null!;
    private MarkAsPaidUseCase _sut = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private FinancialEntry _entry = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IFinancialEntryRepository>();
        _unitOfWork = new ImmediateUnitOfWork();
        _sut = new MarkAsPaidUseCase(_repo.Object, _unitOfWork);

        _entry = new FinancialEntry
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Type = FinancialEntryType.Receivable,
            Description = "Pagamento",
            Amount = 300m,
            DueDate = DateTime.UtcNow.Date,
            Category = "Serviços",
            Status = FinancialEntryStatus.Open
        };

        _repo.Setup(r => r.GetByIdAsync(_entry.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_entry);
        _repo.Setup(r => r.TrySavePaymentAsync(_entry, FinancialEntryStatus.Open, It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    [Test]
    public async Task MarkAsPaid_Full_SavesPaymentConditionallyWithoutRemainder()
    {
        var result = await _sut.ExecuteAsync(_companyId, _entry.Id);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        _repo.Verify(r => r.TrySavePaymentAsync(_entry, FinancialEntryStatus.Open, It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task MarkAsPaid_Partial_AddsRemainderInSameTransaction()
    {
        FinancialEntry? remainder = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => remainder = e);

        var result = await _sut.ExecuteAsync(_companyId, _entry.Id, new MarkAsPaidRequest { PaidAmount = 100m });

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.PartiallyPaid));
        Assert.That(remainder!.Amount, Is.EqualTo(200m));
        Assert.That(_unitOfWork.Calls, Is.EqualTo(1));
    }

    [Test]
    public void MarkAsPaid_SomeoneElsePaidFirst_ThrowsConflictAndAddsNothing()
    {
        _repo.Setup(r => r.TrySavePaymentAsync(_entry, FinancialEntryStatus.Open, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.ThrowsAsync<ConflictException>(() => _sut.ExecuteAsync(_companyId, _entry.Id, new MarkAsPaidRequest { PaidAmount = 100m }));
        _repo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void MarkAsPaid_AlreadyPartiallyPaid_Throws()
    {
        _entry.Status = FinancialEntryStatus.PartiallyPaid;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _entry.Id, new MarkAsPaidRequest { PaidAmount = 50m }));
    }

    [Test]
    public void MarkAsPaid_MoreThanBalance_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _entry.Id, new MarkAsPaidRequest { PaidAmount = 301m }));
    }

    [Test]
    public void MarkAsPaid_NotFound_Throws()
    {
        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid()));
    }
}
