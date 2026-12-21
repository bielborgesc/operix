using Moq;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Financial;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateFinancialEntryUseCaseTests
{
    private Mock<IFinancialEntryRepository> _repo;
    private Mock<IClientRepository> _clientRepo = null!;
    private CreateFinancialEntryUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IFinancialEntryRepository>();
        _clientRepo = new Mock<IClientRepository>();
        _sut = new CreateFinancialEntryUseCase(_repo.Object, _clientRepo.Object);

        _repo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private CreateFinancialEntryRequest ValidRequest(DateTime? dueDate = null) =>
        new(FinancialEntryType.Receivable, "Pagamento OS-0001", null, null,
            500m, dueDate ?? DateTime.UtcNow.Date.AddDays(7), "Serviços", null);

    [Test]
    public async Task CreateEntry_ValidRequest_ReturnsResponse()
    {
        var result = await _sut.ExecuteAsync(_companyId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Amount, Is.EqualTo(500m));
        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Open));
        Assert.That(result.Origin, Is.EqualTo(FinancialEntryOrigin.Manual));
        _repo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateEntry_PastDueDate_StatusIsOverdue()
    {
        var result = await _sut.ExecuteAsync(_companyId, ValidRequest(DateTime.UtcNow.Date.AddDays(-1)), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(FinancialEntryStatus.Overdue));
    }

    [Test]
    public void CreateEntry_EmptyDescription_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Description = "" };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
    }

    [Test]
    public void CreateEntry_ZeroAmount_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Amount = 0 };

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("maior que zero"));
    }

    [Test]
    public void CreateEntry_NegativeAmount_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Amount = -100m };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
    }

    [Test]
    public void CreateEntry_EmptyCategory_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Category = "" };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
    }

    [Test]
    public void CreateEntry_ClientFromAnotherCompany_ThrowsNotFound()
    {
        var request = new CreateFinancialEntryRequest(FinancialEntryType.Receivable, "Serviço", Guid.NewGuid(), null, 100m, DateTime.UtcNow.Date, "Serviços", null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, request));
        _repo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void CreateEntry_AmountAboveLimit_Throws()
    {
        var request = new CreateFinancialEntryRequest(FinancialEntryType.Payable, "Compra", null, null, 1_000_000_000m, DateTime.UtcNow.Date, "Peças", null);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request));
    }

    [Test]
    public void CreateEntry_DueDateBefore2000_Throws()
    {
        var request = new CreateFinancialEntryRequest(FinancialEntryType.Payable, "Compra", null, null, 10m, new DateTime(1999, 1, 1), "Peças", null);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request));
        _repo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
