using Moq;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RegisterCashMovementUseCaseTests
{
    private Mock<ICashRegisterRepository> _cashRepo = null!;
    private RegisterCashMovementUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _sessionId = Guid.NewGuid();

    private CashRegisterSession _openSession = null!;

    [SetUp]
    public void SetUp()
    {
        _cashRepo = new Mock<ICashRegisterRepository>();
        _sut = new RegisterCashMovementUseCase(_cashRepo.Object);

        // Session with R$ 100 opening, one R$ 20 deposit and no withdrawals yet → balance = 120
        _openSession = new CashRegisterSession
        {
            Id = _sessionId,
            CompanyId = _companyId,
            OpeningAmount = 100m,
            Status = CashRegisterStatus.Open,
            Movements =
            [
                new CashRegisterMovement
                {
                    Type = CashRegisterMovementType.Deposit,
                    Amount = 20m
                }
            ],
            Sales = []
        };

        _cashRepo.Setup(r => r.GetByIdAsync(_sessionId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_openSession);
        _cashRepo.Setup(r => r.AddMovementAsync(It.IsAny<CashRegisterMovement>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // RN-PDV-012: withdrawal blocked when balance is insufficient
    [Test]
    public void Withdrawal_InsufficientCashBalance_ThrowsBusinessException()
    {
        // Current balance is 120; trying to withdraw 150
        var request = new CashRegisterMovementRequest { Type = "Withdrawal", Amount = 150m };

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, _sessionId, request, CancellationToken.None));

        Assert.That(ex!.Message, Does.Contain("Saldo insuficiente"));
    }

    // RN-PDV-012: withdrawal allowed when balance is sufficient
    [Test]
    public async Task Withdrawal_SufficientBalance_CreatesMovement()
    {
        // Current balance is 120; withdrawing 50 should succeed
        var request = new CashRegisterMovementRequest { Type = "Withdrawal", Amount = 50m };

        var result = await _sut.ExecuteAsync(_companyId, _userId, _sessionId, request, CancellationToken.None);

        Assert.That(result.Type, Is.EqualTo(CashRegisterMovementType.Withdrawal.ToString()));
        _cashRepo.Verify(r => r.AddMovementAsync(
            It.Is<CashRegisterMovement>(m => m.Type == CashRegisterMovementType.Withdrawal && m.Amount == 50m),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // Deposit is always allowed regardless of current balance
    [Test]
    public async Task Deposit_AlwaysSucceeds()
    {
        var request = new CashRegisterMovementRequest { Type = "Deposit", Amount = 500m };

        var result = await _sut.ExecuteAsync(_companyId, _userId, _sessionId, request, CancellationToken.None);

        Assert.That(result.Type, Is.EqualTo(CashRegisterMovementType.Deposit.ToString()));
        _cashRepo.Verify(r => r.AddMovementAsync(
            It.Is<CashRegisterMovement>(m => m.Type == CashRegisterMovementType.Deposit && m.Amount == 500m),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
