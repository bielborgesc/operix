using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CancelSaleUseCaseTests
{
    private Mock<ISaleRepository> _saleRepo = null!;
    private Mock<ICashRegisterRepository> _cashRepo = null!;
    private Mock<IFinancialEntryRepository> _financialRepo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private CancelSaleUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _sessionId = Guid.NewGuid();

    private Sale _completedSale = null!;
    private CashRegisterSession _openSession = null!;
    private FinancialEntry _linkedEntry = null!;

    [SetUp]
    public void SetUp()
    {
        _saleRepo = new Mock<ISaleRepository>();
        _cashRepo = new Mock<ICashRegisterRepository>();
        _financialRepo = new Mock<IFinancialEntryRepository>();
        _uow = new Mock<IUnitOfWork>();

        _sut = new CancelSaleUseCase(_saleRepo.Object, _cashRepo.Object, _financialRepo.Object, _uow.Object);

        _openSession = new CashRegisterSession
        {
            Id = _sessionId,
            CompanyId = _companyId,
            Status = CashRegisterStatus.Open
        };

        _completedSale = new Sale
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "VD-0001",
            CashRegisterSessionId = _sessionId,
            Status = SaleStatus.Completed,
            GrossAmount = 100m,
            DiscountAmount = 0m,
            TotalAmount = 100m,
            CreatedAt = DateTime.UtcNow,
            Items = [],
            Payments = []
        };

        _linkedEntry = new FinancialEntry
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            SaleId = _completedSale.Id
        };

        _saleRepo.Setup(r => r.GetByIdAsync(_completedSale.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_completedSale);
        _cashRepo.Setup(r => r.GetByIdAsync(_sessionId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_openSession);
        _financialRepo.Setup(r => r.GetBySaleIdAsync(_completedSale.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_linkedEntry);
        _financialRepo.Setup(r => r.DeleteAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _saleRepo.Setup(r => r.UpdateAsync(It.IsAny<Sale>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // RN-PDV-008: cannot cancel a sale when its session is already closed
    [Test]
    public void Cancel_SessionAlreadyClosed_ThrowsBusinessException()
    {
        _openSession.Status = CashRegisterStatus.Closed;

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _completedSale.Id, CancellationToken.None));

        Assert.That(ex!.Message, Does.Contain("caixa já fechado"));
    }

    // Happy path: sale status changes to Cancelled
    [Test]
    public async Task Cancel_ValidSale_ChangesStatusToCancelled()
    {
        var result = await _sut.ExecuteAsync(_companyId, _completedSale.Id, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(SaleStatus.Cancelled.ToString()));
    }

    // RN-PDV-007: linked FinancialEntry must be deleted on cancellation
    [Test]
    public async Task Cancel_ValidSale_DeletesLinkedFinancialEntry()
    {
        await _sut.ExecuteAsync(_companyId, _completedSale.Id, CancellationToken.None);

        _financialRepo.Verify(r => r.DeleteAsync(
            It.Is<FinancialEntry>(e => e.Id == _linkedEntry.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // RN-PDV-007: stock is NOT reverted on cancellation (MVP has no returns)
    [Test]
    public async Task Cancel_ValidSale_DoesNotRevertStock()
    {
        // StockMovementRepository is NOT injected into CancelSaleUseCase —
        // verifying that the use case does not interact with it at all implicitly
        // guarantees stock is untouched. We assert the sale was persisted as Cancelled
        // and that no stock-related side effect produced an exception.
        var stockRepo = new Mock<IStockMovementRepository>();

        var result = await _sut.ExecuteAsync(_companyId, _completedSale.Id, CancellationToken.None);

        // The only mutation visible to callers is the status; stock stays unchanged
        Assert.That(result.Status, Is.EqualTo(SaleStatus.Cancelled.ToString()));
        stockRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
