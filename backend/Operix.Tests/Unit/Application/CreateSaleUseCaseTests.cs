using Moq;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateSaleUseCaseTests
{
    private Mock<ICashRegisterRepository> _cashRepo = null!;
    private Mock<ISaleRepository> _saleRepo = null!;
    private Mock<IProductVariantRepository> _variantRepo = null!;
    private Mock<IClientRepository> _clientRepo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private CreateSaleUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _variantId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();

    private CashRegisterSession _openSession = null!;
    private ProductVariant _variant = null!;

    [SetUp]
    public void SetUp()
    {
        _cashRepo = new Mock<ICashRegisterRepository>();
        _saleRepo = new Mock<ISaleRepository>();
        _variantRepo = new Mock<IProductVariantRepository>();
        _clientRepo = new Mock<IClientRepository>();
        _uow = new Mock<IUnitOfWork>();

        _sut = new CreateSaleUseCase(
            _cashRepo.Object, _saleRepo.Object,
            _variantRepo.Object, _clientRepo.Object,
            _uow.Object);

        // Default open session
        _openSession = new CashRegisterSession
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Status = CashRegisterStatus.Open
        };

        // Default variant with sufficient stock and no attribute values
        _variant = new ProductVariant
        {
            Id = _variantId,
            StockQuantity = 10m,
            PriceOverride = null,
            IsActive = true,
            Product = new Product
            {
                Id = Guid.NewGuid(),
                CompanyId = _companyId,
                Name = "Camiseta Azul",
                BasePrice = 50m
            },
            AttributeValues = []
        };

        _cashRepo.Setup(r => r.GetOpenSessionAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_openSession);
        _variantRepo.Setup(r => r.GetTrackedAsync(_variantId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_variant);
        _variantRepo.Setup(r => r.TryDecrementStockAsync(_variantId, It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _saleRepo.Setup(r => r.GetNextNumberAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("VD-0001");
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);
        _uow.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _uow.Setup(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // Helper: builds a valid single-item, single-payment request
    private CreateSaleRequest ValidRequest(decimal itemQty = 1m, decimal unitPrice = 50m, decimal discount = 0m) =>
        new()
        {
            ClientId = null,
            DiscountAmount = discount,
            Items = [new SaleItemRequest { ProductVariantId = _variantId, Quantity = itemQty }],
            Payments = [new SalePaymentRequest { Method = "Cash", Amount = itemQty * unitPrice - discount }]
        };

    // RN-PDV-003: payments total must equal TotalAmount (gross - discount)
    [Test]
    public void Create_PaymentSumNotEqualTotal_ThrowsBusinessException()
    {
        var request = new CreateSaleRequest
        {
            DiscountAmount = 0m,
            Items = [new SaleItemRequest { ProductVariantId = _variantId, Quantity = 1m }],
            // Total would be 50; we only pay 40 → should fail
            Payments = [new SalePaymentRequest { Method = "Cash", Amount = 40m }]
        };

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));
    }

    // RN-PDV-009: discount cannot exceed gross amount
    [Test]
    public void Create_DiscountGreaterThanGross_ThrowsBusinessException()
    {
        // Gross is 50 (1 unit × R$50); discount of 60 is invalid
        var request = new CreateSaleRequest
        {
            DiscountAmount = 60m,
            Items = [new SaleItemRequest { ProductVariantId = _variantId, Quantity = 1m }],
            Payments = [new SalePaymentRequest { Method = "Cash", Amount = 1m }]
        };

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));
    }

    // RN-EST-002: sale blocked when variant has insufficient stock
    [Test]
    public void Create_InsufficientStock_ThrowsBusinessException()
    {
        _variant.StockQuantity = 0m; // no stock

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None));
    }

    // RN-PDV-004: stock must be decremented atomically in the database
    [Test]
    public async Task Create_ValidSale_DecrementsStock()
    {
        var initialStock = _variant.StockQuantity; // 10

        await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(itemQty: 3m), CancellationToken.None);

        _variantRepo.Verify(r => r.TryDecrementStockAsync(_variantId, 3m, It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(_variant.StockQuantity, Is.EqualTo(initialStock - 3m));
    }

    // RN-EST-002 (race): stock consumed by a concurrent sale between the pre-check
    // and the atomic decrement must abort the sale
    [Test]
    public void Create_ConcurrentSaleConsumedStock_ThrowsBusinessException()
    {
        _variantRepo.Setup(r => r.TryDecrementStockAsync(_variantId, It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None));

        Assert.That(ex!.Message, Does.Contain("Estoque insuficiente"));
        _uow.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // RN-PDV-005: FinancialEntry is staged with Status=Paid
    [Test]
    public async Task Create_ValidSale_CreatesFinancialEntry_WithStatusPaid()
    {
        FinancialEntry? captured = null;
        _uow.Setup(u => u.Add(It.IsAny<FinancialEntry>()))
            .Callback<FinancialEntry>(e => captured = e);

        await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.Status, Is.EqualTo(FinancialEntryStatus.Paid));
        Assert.That(captured.PaidAt, Is.Not.Null);
    }

    // RN-PDV-005: FinancialEntry must have Origin=Sale
    [Test]
    public async Task Create_ValidSale_FinancialEntryOriginIsSale()
    {
        FinancialEntry? captured = null;
        _uow.Setup(u => u.Add(It.IsAny<FinancialEntry>()))
            .Callback<FinancialEntry>(e => captured = e);

        await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.Origin, Is.EqualTo(FinancialEntryOrigin.Sale));
    }

    // RN-PDV-006: SaleItem must store snapshot of product name and unit price
    [Test]
    public async Task Create_ValidSale_SnapshotsProductNameAndPrice()
    {
        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        var item = result.Items.Single();
        Assert.That(item.ProductName, Is.EqualTo("Camiseta Azul"));
        Assert.That(item.UnitPrice, Is.EqualTo(50m));
    }

    // RN-PDV-011: when no client, FinancialEntry description must contain "Consumidor Final"
    [Test]
    public async Task Create_NoClient_FinancialEntryDescriptionContainsConsumidorFinal()
    {
        FinancialEntry? captured = null;
        _uow.Setup(u => u.Add(It.IsAny<FinancialEntry>()))
            .Callback<FinancialEntry>(e => captured = e);

        var request = ValidRequest();
        request.ClientId = null;

        await _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.Description, Does.Contain("Consumidor Final"));
    }

    // RN-PDV-011: when client is provided, FinancialEntry description must contain client name
    [Test]
    public async Task Create_WithClient_FinancialEntryDescriptionContainsClientName()
    {
        var client = new Client
        {
            Id = _clientId,
            CompanyId = _companyId,
            Name = "Maria Silva",
            Phone = "11999999999"
        };
        _clientRepo.Setup(r => r.GetByIdAsync(_clientId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);

        FinancialEntry? captured = null;
        _uow.Setup(u => u.Add(It.IsAny<FinancialEntry>()))
            .Callback<FinancialEntry>(e => captured = e);

        var request = ValidRequest();
        request.ClientId = _clientId;

        await _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.Description, Does.Contain("Maria Silva"));
    }
}
