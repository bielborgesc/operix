using System.Globalization;
using Moq;
using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class SaleUseCaseTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _sessionId = Guid.NewGuid();

    private Mock<ICashRegisterRepository> _cashRegister = null!;
    private Mock<ISaleRepository> _sales = null!;
    private Mock<IProductVariantRepository> _variants = null!;
    private Mock<IStockMovementRepository> _movements = null!;
    private Mock<IFinancialEntryRepository> _entries = null!;
    private Mock<IClientRepository> _clients = null!;
    private Mock<ICompanyRepository> _companies = null!;
    private ImmediateUnitOfWork _unitOfWork = null!;
    private ProductVariant _variant = null!;
    private Sale? _savedSale;

    private CompanyRequester Owner => new(_companyId, _userId, CompanyRole.Owner);
    private CompanyRequester Technician => new(_companyId, _userId, CompanyRole.Technician);

    [SetUp]
    public void SetUp()
    {
        _cashRegister = new Mock<ICashRegisterRepository>();
        _sales = new Mock<ISaleRepository>();
        _variants = new Mock<IProductVariantRepository>();
        _movements = new Mock<IStockMovementRepository>();
        _entries = new Mock<IFinancialEntryRepository>();
        _clients = new Mock<IClientRepository>();
        _companies = new Mock<ICompanyRepository>();
        _unitOfWork = new ImmediateUnitOfWork();
        _savedSale = null;

        var product = Product.Create(_companyId, null, "Camiseta Azul M", null, 40m, null, true, Now);
        _variant = product.Variants.Single();
        _variant.StockQuantity = 3m;

        _cashRegister.Setup(r => r.LockOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_sessionId);
        _variants.Setup(r => r.GetByIdAsync(_variant.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_variant);
        _variants.Setup(r => r.TryChangeStockAsync(_variant.Id, _companyId, It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _companies.Setup(r => r.NextSaleNumberAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _sales.Setup(r => r.AddAsync(It.IsAny<Sale>(), It.IsAny<CancellationToken>()))
            .Callback<Sale, CancellationToken>((s, _) => _savedSale = s);
        _sales.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _savedSale);
    }

    private CreateSaleUseCase CreateSale() => new(_cashRegister.Object, _sales.Object, _variants.Object,
        _movements.Object, _entries.Object, _clients.Object, _companies.Object, _unitOfWork);

    private CreateSaleRequest SaleOf(decimal quantity, params SalePaymentRequest[] payments) => new(
        Guid.NewGuid(), null, null, [new SaleItemRequest(_variant.Id, quantity)], payments.ToList());

    [Test]
    public async Task CreateSale_MixedPayment_SavesSaleStockExitAndPaidReceivable()
    {
        FinancialEntry? entry = null;
        _entries.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Callback<FinancialEntry, CancellationToken>((e, _) => entry = e);

        var result = await CreateSale().ExecuteAsync(Owner,
            SaleOf(2m, new SalePaymentRequest(PaymentMethod.Pix, 50m), new SalePaymentRequest(PaymentMethod.Cash, 30m)));

        Assert.That(result.Created, Is.True);
        Assert.That(result.Sale.Number, Is.EqualTo("VD-0001"));
        Assert.That(result.Sale.TotalAmount, Is.EqualTo(80m));
        _variants.Verify(r => r.TryChangeStockAsync(_variant.Id, _companyId, -2m, It.IsAny<CancellationToken>()), Times.Once);
        _movements.Verify(r => r.AddRangeAsync(
            It.Is<IEnumerable<StockMovement>>(m => m.Single().Type == StockMovementType.Out && m.Single().Quantity == 2m),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(entry!.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(entry.Amount, Is.EqualTo(80m));
        Assert.That(_unitOfWork.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task CreateSale_RepeatedRequestId_ReturnsExistingSaleWithoutSellingAgain()
    {
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m));
        var existing = ExistingSale(_userId, SaleRequestFingerprint.Compute(request));

        var result = await CreateSale().ExecuteAsync(Owner, request);

        Assert.That(result.Created, Is.False);
        Assert.That(result.Sale.Number, Is.EqualTo("VD-0007"));
        _variants.Verify(r => r.TryChangeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
        _companies.Verify(r => r.NextSaleNumberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private Sale ExistingSale(Guid soldBy, string requestHash)
    {
        var existing = Sale.Start(_companyId, _sessionId, soldBy, null, Guid.NewGuid(), Now);
        existing.Number = "VD-0007";
        existing.RequestHash = requestHash;
        _sales.Setup(r => r.GetByRequestIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _sales.Setup(r => r.GetByIdAsync(existing.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        return existing;
    }

    [Test]
    public void CreateSale_RequestIdReusedWithOtherItems_ThrowsConflict()
    {
        var first = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m));
        ExistingSale(_userId, SaleRequestFingerprint.Compute(first));
        var changed = first with { Items = [new SaleItemRequest(_variant.Id, 2m)] };

        var error = Assert.ThrowsAsync<ConflictException>(() => CreateSale().ExecuteAsync(Owner, changed));
        Assert.That(error!.Message, Is.EqualTo("requestId já usado com outros dados."));
    }

    [Test]
    public void CreateSale_RequestIdOfAnotherSeller_ThrowsConflict()
    {
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m));
        ExistingSale(Guid.NewGuid(), SaleRequestFingerprint.Compute(request));

        Assert.ThrowsAsync<ConflictException>(() => CreateSale().ExecuteAsync(Owner, request));
    }

    [Test]
    public void Fingerprint_SameContentWithDifferentDecimalScale_IsEqual()
    {
        var requestId = Guid.NewGuid();
        var a = new CreateSaleRequest(requestId, null, null, [new SaleItemRequest(_variant.Id, 1m)], [new SalePaymentRequest(PaymentMethod.Pix, 40m)]);
        var b = new CreateSaleRequest(requestId, null, null, [new SaleItemRequest(_variant.Id, 1.000m)], [new SalePaymentRequest(PaymentMethod.Pix, 40.00m)], 0.00m);
        var c = a with { Payments = [new SalePaymentRequest(PaymentMethod.Cash, 40m)] };

        Assert.That(SaleRequestFingerprint.Compute(a), Is.EqualTo(SaleRequestFingerprint.Compute(b)));
        Assert.That(SaleRequestFingerprint.Compute(a), Is.Not.EqualTo(SaleRequestFingerprint.Compute(c)));
    }

    [Test]
    public async Task CreateSale_SavesTheRequestFingerprint()
    {
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m));

        await CreateSale().ExecuteAsync(Owner, request);

        Assert.That(_savedSale!.RequestHash, Is.EqualTo(SaleRequestFingerprint.Compute(request)));
    }

    [Test]
    public void CreateSale_WithoutRequestId_Throws()
    {
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m)) with { RequestId = Guid.Empty };

        Assert.ThrowsAsync<BusinessException>(() => CreateSale().ExecuteAsync(Owner, request));
    }

    [Test]
    public void CreateSale_NoOpenRegister_Throws()
    {
        _cashRegister.Setup(r => r.LockOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);

        var error = Assert.ThrowsAsync<BusinessException>(() =>
            CreateSale().ExecuteAsync(Owner, SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m))));
        Assert.That(error!.Message, Does.StartWith("Não há caixa aberto"));
    }

    [Test]
    public void CreateSale_RegisterOnScreenIsNoLongerTheOpenOne_ThrowsConflict()
    {
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m)) with { CashRegisterSessionId = Guid.NewGuid() };

        Assert.ThrowsAsync<ConflictException>(() => CreateSale().ExecuteAsync(Owner, request));
    }

    [Test]
    public void CreateSale_VariantOfAnotherCompany_ThrowsNotFound()
    {
        var request = new CreateSaleRequest(Guid.NewGuid(), null, null,
            [new SaleItemRequest(Guid.NewGuid(), 1m)], [new SalePaymentRequest(PaymentMethod.Cash, 40m)]);

        Assert.ThrowsAsync<NotFoundException>(() => CreateSale().ExecuteAsync(Owner, request));
    }

    [Test]
    public void CreateSale_ClientOfAnotherCompany_ThrowsNotFound()
    {
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m)) with { ClientId = Guid.NewGuid() };

        Assert.ThrowsAsync<NotFoundException>(() => CreateSale().ExecuteAsync(Owner, request));
    }

    [Test]
    public void CreateSale_TechnicianWithClientOutsideTheirOrders_ThrowsNotFound()
    {
        var client = new Client { Id = Guid.NewGuid(), CompanyId = _companyId, Name = "Maria" };
        _clients.Setup(r => r.GetByIdAsync(client.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(client);
        var request = SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m)) with { ClientId = client.Id };

        Assert.ThrowsAsync<NotFoundException>(() => CreateSale().ExecuteAsync(Technician, request));
    }

    [Test]
    public void CreateSale_PaymentsShortOfTotal_DoesNotReserveNumberOrStock()
    {
        var error = Assert.ThrowsAsync<BusinessException>(() =>
            CreateSale().ExecuteAsync(Owner, SaleOf(2m, new SalePaymentRequest(PaymentMethod.Pix, 70m))));

        Assert.That(error!.Message, Is.EqualTo("Faltam R$ 10,00 para fechar o total."));
        _companies.Verify(r => r.NextSaleNumberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _variants.Verify(r => r.TryChangeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void CreateSale_StockTakenByAnotherSale_ThrowsWithStoredStockAndSavesNothing()
    {
        _variants.Setup(r => r.TryChangeStockAsync(_variant.Id, _companyId, -1m, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _variants.Setup(r => r.GetStockAsync(_variant.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(0m);

        var error = Assert.ThrowsAsync<BusinessException>(() =>
            CreateSale().ExecuteAsync(Owner, SaleOf(1m, new SalePaymentRequest(PaymentMethod.Cash, 40m))));

        Assert.That(error!.Message, Is.EqualTo("Estoque insuficiente para 'Camiseta Azul M' — disponível: 0."));
        _sales.Verify(r => r.AddAsync(It.IsAny<Sale>(), It.IsAny<CancellationToken>()), Times.Never);
        _entries.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private Sale CompletedSale(Guid sessionId, Guid soldBy)
    {
        var sale = Sale.Start(_companyId, sessionId, soldBy, null, Guid.NewGuid(), Now);
        sale.Status = SaleStatus.Completed;
        _sales.Setup(r => r.GetByIdAsync(sale.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(sale);
        return sale;
    }

    private CancelSaleUseCase CancelSale() =>
        new(_sales.Object, _cashRegister.Object, _entries.Object, _variants.Object, _movements.Object, _unitOfWork);

    [Test]
    public async Task CancelSale_ReceivableNoteUsesBrasiliaTime()
    {
        var sale = CompletedSale(_sessionId, _userId);
        sale.Number = "VD-0004";
        var entry = new FinancialEntry { Id = Guid.NewGuid(), CompanyId = _companyId, SaleId = sale.Id, Status = FinancialEntryStatus.Paid };
        _entries.Setup(r => r.GetBySaleIdAsync(sale.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(entry);
        _sales.Setup(r => r.TrySaveCancellationAsync(sale, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var before = BrazilTime.FromUtc(DateTime.UtcNow);
        await CancelSale().ExecuteAsync(Owner, sale.Id);
        var after = BrazilTime.FromUtc(DateTime.UtcNow);

        Assert.That(entry.Notes, Does.Not.Contain("UTC"));
        var written = DateTime.ParseExact(
            entry.Notes!.Replace("Venda VD-0004 cancelada em ", "").TrimEnd('.'), "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        Assert.That(written, Is.InRange(before.AddSeconds(-before.Second - 1), after));
    }

    [Test]
    public async Task CancelSale_OpenSession_ReturnsStockAndCancelsReceivableWithoutDeletingIt()
    {
        var sale = CompletedSale(_sessionId, _userId);
        sale.Number = "VD-0003";
        sale.Items.Add(new SaleItem { Id = Guid.NewGuid(), ProductVariantId = _variant.Id, ProductName = "Camiseta", Quantity = 2m });
        var entry = new FinancialEntry { Id = Guid.NewGuid(), CompanyId = _companyId, SaleId = sale.Id, Status = FinancialEntryStatus.Paid };
        _entries.Setup(r => r.GetBySaleIdAsync(sale.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(entry);
        _sales.Setup(r => r.TrySaveCancellationAsync(sale, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var response = await CancelSale().ExecuteAsync(Owner, sale.Id);

        Assert.That(response.Status, Is.EqualTo("Cancelled"));
        _variants.Verify(r => r.TryChangeStockAsync(_variant.Id, _companyId, 2m, It.IsAny<CancellationToken>()), Times.Once);
        _movements.Verify(r => r.AddRangeAsync(
            It.Is<IEnumerable<StockMovement>>(m => m.Single().Reason == "Cancelamento da venda VD-0003"),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(entry.Status, Is.EqualTo(FinancialEntryStatus.Cancelled));
        _entries.Verify(r => r.UpdateAsync(entry, It.IsAny<CancellationToken>()), Times.Once);
        _entries.Verify(r => r.DeleteAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.That(_unitOfWork.Calls, Is.EqualTo(1));
    }

    [Test]
    public void CancelSale_CancelledMeanwhile_ThrowsConflictAndKeepsReceivable()
    {
        var sale = CompletedSale(_sessionId, _userId);
        _sales.Setup(r => r.TrySaveCancellationAsync(sale, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.ThrowsAsync<ConflictException>(() => CancelSale().ExecuteAsync(Owner, sale.Id));
        _entries.Verify(r => r.UpdateAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
        _variants.Verify(r => r.TryChangeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void CancelSale_RegisterAlreadyClosed_Throws()
    {
        var sale = CompletedSale(Guid.NewGuid(), _userId);

        Assert.ThrowsAsync<BusinessException>(() => CancelSale().ExecuteAsync(Owner, sale.Id));
    }

    [Test]
    public void CancelSale_UnknownSale_ThrowsNotFound()
    {
        Assert.ThrowsAsync<NotFoundException>(() => CancelSale().ExecuteAsync(Owner, Guid.NewGuid()));
    }

    [Test]
    public void GetSale_TechnicianAskingForSomeoneElsesSale_ThrowsNotFound()
    {
        var sale = CompletedSale(_sessionId, soldBy: Guid.NewGuid());

        Assert.ThrowsAsync<NotFoundException>(() => new GetSaleByIdUseCase(_sales.Object).ExecuteAsync(Technician, sale.Id));
    }

    [Test]
    public async Task GetSales_Technician_FiltersBySeller()
    {
        SaleFilter? filter = null;
        _sales.Setup(r => r.GetPagedAsync(It.IsAny<SaleFilter>(), 1, 20, It.IsAny<CancellationToken>()))
            .Callback<SaleFilter, int, int, CancellationToken>((f, _, _, _) => filter = f)
            .ReturnsAsync(([], 0));

        await new GetSalesUseCase(_sales.Object).ExecuteAsync(Technician, 0, 0, null, null, null);

        Assert.That(filter!.SoldByUserId, Is.EqualTo(_userId));
    }

    [Test]
    public void OpenRegister_AlreadyOpen_ThrowsConflict()
    {
        var open = CashRegisterSession.Open(_companyId, _userId, 0m, Now);
        _cashRegister.Setup(r => r.GetOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(open);

        var error = Assert.ThrowsAsync<ConflictException>(() =>
            new OpenCashRegisterUseCase(_cashRegister.Object).ExecuteAsync(Owner, new OpenCashRegisterRequest(100m)));
        Assert.That(error!.Message, Is.EqualTo(CashRegisterSession.AlreadyOpenMessage));
    }

    [Test]
    public void CloseRegister_NoneOpen_Throws()
    {
        _cashRegister.Setup(r => r.LockOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);

        Assert.ThrowsAsync<BusinessException>(() =>
            new CloseCashRegisterUseCase(_cashRegister.Object, _unitOfWork).ExecuteAsync(Owner, new CloseCashRegisterRequest(10m)));
    }

    [Test]
    public async Task CloseRegister_ByTechnician_ReturnsConfirmationWithoutCompanyTotals()
    {
        var session = CashRegisterSession.Open(_companyId, _userId, 50m, Now);
        _cashRegister.Setup(r => r.LockOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(session.Id);
        _cashRegister.Setup(r => r.GetByIdAsync(session.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var response = await new CloseCashRegisterUseCase(_cashRegister.Object, _unitOfWork)
            .ExecuteAsync(Technician, new CloseCashRegisterRequest(50m));

        Assert.That(response.Status, Is.EqualTo("Closed"));
        Assert.That(response.TotalSales, Is.Null);
        Assert.That(response.SaleCount, Is.Null);
        Assert.That(response.Movements, Is.Empty);
    }

    [Test]
    public async Task CloseRegister_ByOwner_ReturnsTotals()
    {
        var session = CashRegisterSession.Open(_companyId, _userId, 50m, Now);
        _cashRegister.Setup(r => r.LockOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(session.Id);
        _cashRegister.Setup(r => r.GetByIdAsync(session.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var response = await new CloseCashRegisterUseCase(_cashRegister.Object, _unitOfWork)
            .ExecuteAsync(Owner, new CloseCashRegisterRequest(50m));

        Assert.That(response.TotalSales, Is.Zero);
        Assert.That(response.Movements, Has.Count.EqualTo(2));
    }

    [Test]
    public void RegisterMovement_SessionThatIsNotTheOpenOne_Throws()
    {
        var oldSession = CashRegisterSession.Open(_companyId, _userId, 50m, Now);
        _cashRegister.Setup(r => r.GetByIdAsync(oldSession.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(oldSession);
        var sut = new RegisterCashMovementUseCase(_cashRegister.Object, _unitOfWork);

        Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(Owner, oldSession.Id,
            new CashRegisterMovementRequest(CashRegisterMovementType.Deposit, 10m, null)));
        _cashRegister.Verify(r => r.AddMovementAsync(It.IsAny<CashRegisterMovement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task RegisterMovement_WithdrawalWithinBalance_IsSaved()
    {
        var session = CashRegisterSession.Open(_companyId, _userId, 50m, Now);
        _cashRegister.Setup(r => r.LockOpenSessionAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(session.Id);
        _cashRegister.Setup(r => r.GetByIdAsync(session.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var sut = new RegisterCashMovementUseCase(_cashRegister.Object, _unitOfWork);

        var response = await sut.ExecuteAsync(Owner, session.Id,
            new CashRegisterMovementRequest(CashRegisterMovementType.Withdrawal, 50m, " Depósito no banco "));

        Assert.That(response.Notes, Is.EqualTo("Depósito no banco"));
        _cashRegister.Verify(r => r.AddMovementAsync(It.IsAny<CashRegisterMovement>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
