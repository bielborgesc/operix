using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Financial;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class MarkAsPaidUseCaseTests
{
    private Mock<IFinancialEntryRepository> _repo;
    private MarkAsPaidUseCase _sut;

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
    }

    [Test]
    public async Task MarkAsPaid_OpenEntry_SetsStatusAndPaidAt()
    {
        var result = await _sut.ExecuteAsync(_companyId, _entry.Id, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(result.PaidAt, Is.Not.Null);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task MarkAsPaid_OverdueEntry_SetsStatusToPaid()
    {
        _entry.Status = FinancialEntryStatus.Overdue;

        var result = await _sut.ExecuteAsync(_companyId, _entry.Id, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Paid));
    }

    [Test]
    public void MarkAsPaid_AlreadyPaid_ThrowsBusinessException()
    {
        _entry.Status = FinancialEntryStatus.Paid;

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _entry.Id, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("já está marcado"));
    }

    [Test]
    public void MarkAsPaid_NotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FinancialEntry?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(), CancellationToken.None));
    }
}
