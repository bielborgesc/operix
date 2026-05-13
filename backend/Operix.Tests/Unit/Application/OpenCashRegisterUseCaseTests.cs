using Moq;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class OpenCashRegisterUseCaseTests
{
    private Mock<ICashRegisterRepository> _cashRepo = null!;
    private OpenCashRegisterUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    [SetUp]
    public void SetUp()
    {
        _cashRepo = new Mock<ICashRegisterRepository>();
        _sut = new OpenCashRegisterUseCase(_cashRepo.Object);

        _cashRepo.Setup(r => r.GetOpenSessionAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CashRegisterSession?)null);
        _cashRepo.Setup(r => r.AddSessionAsync(It.IsAny<CashRegisterSession>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _cashRepo.Setup(r => r.AddMovementAsync(It.IsAny<CashRegisterMovement>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // RN-PDV-002: cannot open a second session when one is already open
    [Test]
    public void Open_WhenAlreadyOpen_ThrowsBusinessException()
    {
        _cashRepo.Setup(r => r.GetOpenSessionAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashRegisterSession
            {
                Id = Guid.NewGuid(),
                CompanyId = _companyId,
                Status = CashRegisterStatus.Open
            });

        var request = new OpenCashRegisterRequest { OpeningAmount = 100m };

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));

        Assert.That(ex!.Message, Does.Contain("caixa aberto"));
    }

    // Happy path: no open session → creates session and opening movement
    [Test]
    public async Task Open_WhenNoneOpen_CreatesSessionAndOpeningMovement()
    {
        var request = new OpenCashRegisterRequest { OpeningAmount = 200m };

        var result = await _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(CashRegisterStatus.Open.ToString()));
        Assert.That(result.OpeningAmount, Is.EqualTo(200m));
        _cashRepo.Verify(r => r.AddSessionAsync(It.IsAny<CashRegisterSession>(), It.IsAny<CancellationToken>()), Times.Once);
        _cashRepo.Verify(r => r.AddMovementAsync(
            It.Is<CashRegisterMovement>(m => m.Type == CashRegisterMovementType.Opening && m.Amount == 200m),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
