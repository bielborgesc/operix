using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class GetCashRegisterReportUseCaseTests
{
    private Mock<ICashRegisterRepository> _cashRepo = null!;
    private GetCashRegisterReportUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _sessionId = Guid.NewGuid();

    private CashRegisterSession _session = null!;

    [SetUp]
    public void SetUp()
    {
        _cashRepo = new Mock<ICashRegisterRepository>();
        _sut = new GetCashRegisterReportUseCase(_cashRepo.Object);

        // Session: opening 100; sales: 80 (50 Pix + 30 Cash), 40 (CreditCard),
        // 25 (DebitCard) and a cancelled 999 that must be ignored;
        // movements: withdrawal 20, deposit 10
        _session = new CashRegisterSession
        {
            Id = _sessionId,
            CompanyId = _companyId,
            OpeningAmount = 100m,
            Status = CashRegisterStatus.Open,
            Sales =
            [
                BuildSale(SaleStatus.Completed, 80m,
                    (PaymentMethod.Pix, 50m), (PaymentMethod.Cash, 30m)),
                BuildSale(SaleStatus.Completed, 40m, (PaymentMethod.CreditCard, 40m)),
                BuildSale(SaleStatus.Completed, 25m, (PaymentMethod.DebitCard, 25m)),
                BuildSale(SaleStatus.Cancelled, 999m, (PaymentMethod.Cash, 999m))
            ],
            Movements =
            [
                new CashRegisterMovement { Type = CashRegisterMovementType.Opening, Amount = 100m },
                new CashRegisterMovement { Type = CashRegisterMovementType.Withdrawal, Amount = 20m },
                new CashRegisterMovement { Type = CashRegisterMovementType.Deposit, Amount = 10m }
            ]
        };

        _cashRepo.Setup(r => r.GetByIdAsync(_sessionId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_session);
    }

    private static Sale BuildSale(SaleStatus status, decimal total, params (PaymentMethod Method, decimal Amount)[] payments) =>
        new()
        {
            Id = Guid.NewGuid(),
            Status = status,
            TotalAmount = total,
            Payments = payments
                .Select(p => new SalePayment { Method = p.Method, Amount = p.Amount })
                .ToList()
        };

    [Test]
    public void Report_SessionNotFound_ThrowsNotFoundException()
    {
        Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.ExecuteAsync(_companyId, Guid.NewGuid(), CancellationToken.None));
    }

    // Cancelled sales must not count towards any total
    [Test]
    public async Task Report_ExcludesCancelledSales()
    {
        var report = await _sut.ExecuteAsync(_companyId, _sessionId, CancellationToken.None);

        Assert.That(report.TotalSales, Is.EqualTo(145m)); // 80 + 40 + 25
    }

    [Test]
    public async Task Report_AggregatesTotalsByPaymentMethod()
    {
        var report = await _sut.ExecuteAsync(_companyId, _sessionId, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(report.TotalByCash, Is.EqualTo(30m));
            Assert.That(report.TotalByCard, Is.EqualTo(65m)); // 40 credit + 25 debit
            Assert.That(report.TotalByPix, Is.EqualTo(50m));
        });
    }

    [Test]
    public async Task Report_AggregatesWithdrawalsAndDeposits()
    {
        var report = await _sut.ExecuteAsync(_companyId, _sessionId, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(report.TotalWithdrawals, Is.EqualTo(20m));
            Assert.That(report.TotalDeposits, Is.EqualTo(10m));
        });
    }

    // RN-PDV-012 formula: Opening + CashSales + Deposits − Withdrawals
    [Test]
    public async Task Report_ComputesExpectedCashBalance()
    {
        var report = await _sut.ExecuteAsync(_companyId, _sessionId, CancellationToken.None);

        Assert.That(report.ExpectedCashBalance, Is.EqualTo(100m + 30m + 10m - 20m));
    }

    [Test]
    public async Task Report_OpenSession_DifferenceIsNull()
    {
        var report = await _sut.ExecuteAsync(_companyId, _sessionId, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(report.DeclaredClosingAmount, Is.Null);
            Assert.That(report.Difference, Is.Null);
        });
    }

    [Test]
    public async Task Report_ClosedSession_ComputesDifferenceAgainstDeclaredAmount()
    {
        _session.Status = CashRegisterStatus.Closed;
        _session.ClosingAmount = 115m; // expected is 120 → short by 5

        var report = await _sut.ExecuteAsync(_companyId, _sessionId, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(report.DeclaredClosingAmount, Is.EqualTo(115m));
            Assert.That(report.Difference, Is.EqualTo(-5m));
        });
    }
}
