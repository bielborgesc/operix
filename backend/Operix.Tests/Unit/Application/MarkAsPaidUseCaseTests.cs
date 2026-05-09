using Moq;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Financial;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class MarkAsPaidUseCaseTests
{
    private Mock<IFinancialEntryRepository> _repo = null!;
    private MarkAsPaidUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private FinancialEntry _entry = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IFinancialEntryRepository>();
        _sut = new MarkAsPaidUseCase(_repo.Object);

        _entry = new FinancialEntry
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Type = FinancialEntryType.Receivable,
            Description = "Pagamento",
            Amount = 300m,
            DueDate = DateTime.UtcNow.Date,
            Category = "Serviços",
            Status = FinancialEntryStatus.Open,
            Origin = FinancialEntryOrigin.Manual,
            CreatedAt = DateTime.UtcNow
        };

        _repo.Setup(r => r.GetByIdAsync(_entry.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_entry);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task MarkAsPaid_OpenEntry_SetsStatusAndPaidAt()
    {
        var result = await _sut.ExecuteAsync(_companyId, _entry.Id, null, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(result.PaidAt, Is.Not.Null);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task MarkAsPaid_OverdueEntry_SetsStatusToPaid()
    {
        _entry.Status = FinancialEntryStatus.Overdue;

        var result = await _sut.ExecuteAsync(_companyId, _entry.Id, null, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
    }

    [Test]
    public void MarkAsPaid_AlreadyPaid_ThrowsBusinessException()
    {
        _entry.Status = FinancialEntryStatus.Paid;

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _entry.Id, null, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("já está marcado"));
    }

    [Test]
    public void MarkAsPaid_NotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FinancialEntry?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(), null, CancellationToken.None));
    }

    // ── Novos testes: paidAmount >= total → Paid ──────────────────────────────

    [Test]
    public async Task MarkAsPaid_PaidAmountEqualToTotal_SetsStatusToPaid()
    {
        var result = await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 300m }, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(result.PaidAt, Is.Not.Null);
    }

    [Test]
    public async Task MarkAsPaid_PaidAmountGreaterThanTotal_SetsStatusToPaid()
    {
        var result = await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 999m }, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        // When full payment, no residual entry should be created
        _repo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── Novos testes: pagamento parcial → PartiallyPaid ──────────────────────

    [Test]
    public async Task MarkAsPaid_PartialAmount_SetsStatusToPartiallyPaid()
    {
        var result = await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 100m }, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.PartiallyPaid));
        Assert.That(result.PaidAmount, Is.EqualTo(100m));
    }

    [Test]
    public async Task MarkAsPaid_PartialAmount_CreatesResidualEntry()
    {
        await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 100m }, CancellationToken.None);

        _repo.Verify(r => r.AddAsync(
            It.Is<FinancialEntry>(e =>
                e.Amount == 200m &&               // 300 - 100 = 200 (saldo correto)
                e.Status == FinancialEntryStatus.Open &&
                e.CompanyId == _companyId &&
                e.Description.Contains("saldo")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task MarkAsPaid_PartialAmount_ResidualEntryHasDueDatePlus30Days()
    {
        FinancialEntry? capturedEntry = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => capturedEntry = e)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 100m }, CancellationToken.None);

        Assert.That(capturedEntry, Is.Not.Null);
        Assert.That(capturedEntry!.DueDate, Is.EqualTo(_entry.DueDate.AddDays(30)));
    }

    [Test]
    public void MarkAsPaid_ZeroPaidAmount_ThrowsBusinessException()
    {
        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _entry.Id,
                new MarkAsPaidRequest { PaidAmount = 0m }, CancellationToken.None));

        Assert.That(ex!.Message, Does.Contain("maior que zero"));
    }

    [Test]
    public void MarkAsPaid_NegativePaidAmount_ThrowsBusinessException()
    {
        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _entry.Id,
                new MarkAsPaidRequest { PaidAmount = -50m }, CancellationToken.None));

        Assert.That(ex!.Message, Does.Contain("maior que zero"));
    }

    [Test]
    public async Task MarkAsPaid_PartialAmount_ResidualEntryPreservesParentEntryId()
    {
        var parentId = Guid.NewGuid();
        _entry.ParentEntryId = parentId;

        FinancialEntry? capturedEntry = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => capturedEntry = e)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 100m }, CancellationToken.None);

        // When entry already has a parentEntryId, the residual should keep the same parent (chain)
        Assert.That(capturedEntry!.ParentEntryId, Is.EqualTo(parentId));
    }

    [Test]
    public async Task MarkAsPaid_PartialAmountOnFirstEntry_ResidualUsesEntryIdAsParent()
    {
        // Entry has no parent yet — residual's ParentEntryId should be the entry's own Id
        _entry.ParentEntryId = null;

        FinancialEntry? capturedEntry = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => capturedEntry = e)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _entry.Id,
            new MarkAsPaidRequest { PaidAmount = 100m }, CancellationToken.None);

        Assert.That(capturedEntry!.ParentEntryId, Is.EqualTo(_entry.Id));
    }
}
