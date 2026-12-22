using Moq;
using Operix.Application.Common;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;
using Operix.Infrastructure.Documents;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class GetSalePdfUseCaseTests
{
    private Mock<ISaleRepository> _saleRepo = null!;
    private Mock<ICompanyRepository> _companyRepo = null!;
    private Mock<IUserRepository> _userRepo = null!;
    private GetSalePdfUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    private CompanyRequester Owner => new(_companyId, Guid.NewGuid(), CompanyRole.Owner);

    private Sale _sale = null!;
    private Company _company = null!;

    [SetUp]
    public void SetUp()
    {
        _saleRepo = new Mock<ISaleRepository>();
        _companyRepo = new Mock<ICompanyRepository>();
        _userRepo = new Mock<IUserRepository>();

        _sut = new GetSalePdfUseCase(_saleRepo.Object, _companyRepo.Object, _userRepo.Object);

        _sale = new Sale
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "VD-0042",
            SoldByUserId = _userId,
            GrossAmount = 100m,
            DiscountAmount = 10m,
            TotalAmount = 90m,
            Status = SaleStatus.Completed,
            ClosedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            Items =
            [
                new SaleItem
                {
                    Id = Guid.NewGuid(),
                    ProductName = "Camiseta",
                    VariantDescription = "Cor: Azul, Tamanho: M",
                    Quantity = 2m,
                    UnitPrice = 50m,
                    Subtotal = 100m
                }
            ],
            Payments =
            [
                new SalePayment { Id = Guid.NewGuid(), Method = PaymentMethod.Pix, Amount = 90m }
            ]
        };

        _company = new Company
        {
            Id = _companyId,
            Name = "Empresa Teste",
            Phone = "(11) 99999-9999",
            Address = new Address
            {
                Street = "Rua das Flores",
                Number = "123",
                Neighborhood = "Centro",
                City = "São Paulo",
                State = "SP"
            }
        };

        _saleRepo.Setup(r => r.GetByIdAsync(_sale.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_sale);
        _companyRepo.Setup(r => r.GetByIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_company);
        _userRepo.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = _userId, Name = "João Atendente" });
    }

    [Test]
    public void Pdf_SaleNotFound_ThrowsNotFoundException()
    {
        Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.ExecuteAsync(Owner, Guid.NewGuid(), CancellationToken.None));
    }

    [Test]
    public async Task Pdf_ValidSale_ReturnsCompanyAndAttendantData()
    {
        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(data.CompanyName, Is.EqualTo("Empresa Teste"));
            Assert.That(data.CompanyPhone, Is.EqualTo("(11) 99999-9999"));
            Assert.That(data.SoldByUserName, Is.EqualTo("João Atendente"));
            Assert.That(data.Sale.Number, Is.EqualTo("VD-0042"));
        });
    }

    [Test]
    public async Task Pdf_BuildsSingleLineCompanyAddress()
    {
        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);

        Assert.That(data.CompanyAddress,
            Is.EqualTo("Rua das Flores, 123, Centro, São Paulo, SP"));
    }

    [Test]
    public async Task Pdf_CompanyWithoutAddress_AddressIsNull()
    {
        _company.Address = new Address();

        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);

        Assert.That(data.CompanyAddress, Is.Null);
    }

    [Test]
    public async Task Pdf_UnknownAttendant_UsesPlaceholderName()
    {
        _userRepo.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);

        Assert.That(data.SoldByUserName, Is.EqualTo("—"));
    }

    // Fase 3: the receipt document itself must render a valid, non-empty PDF
    [Test]
    public async Task Pdf_Generate_ProducesValidPdfBytes()
    {
        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);

        var bytes = SaleReceiptDocument.Generate(data);

        Assert.That(bytes, Is.Not.Null.And.Not.Empty);
        // "%PDF" magic header
        Assert.That(bytes.Take(4), Is.EqualTo("%PDF"u8.ToArray()));
    }

    // No client on the sale → receipt renders "Consumidor Final" (visual check is in the
    // document; here we at least guarantee generation succeeds without a client)
    [Test]
    public async Task Pdf_Generate_WithoutClient_Succeeds()
    {
        _sale.ClientId = null;
        _sale.Client = null;

        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);
        var bytes = SaleReceiptDocument.Generate(data);

        Assert.That(bytes, Is.Not.Empty);
    }

    [Test]
    public void Execute_TechnicianAskingForSomeoneElsesSale_ThrowsNotFound()
    {
        var technician = new CompanyRequester(_companyId, Guid.NewGuid(), CompanyRole.Technician);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(technician, _sale.Id, CancellationToken.None));
    }

    [Test]
    public async Task Execute_TechnicianAskingForOwnSale_ReturnsReceiptData()
    {
        var technician = new CompanyRequester(_companyId, _userId, CompanyRole.Technician);

        var data = await _sut.ExecuteAsync(technician, _sale.Id, CancellationToken.None);

        Assert.That(data.Sale.Number, Is.EqualTo("VD-0042"));
    }

    [Test]
    public async Task Execute_PrintsTheSaleTimeInBrasiliaTime()
    {
        _sale.ClosedAt = new DateTime(2026, 12, 21, 15, 30, 0, DateTimeKind.Unspecified);

        var data = await _sut.ExecuteAsync(Owner, _sale.Id, CancellationToken.None);

        Assert.That(data.SoldAtLocal, Is.EqualTo(new DateTime(2026, 12, 21, 12, 30, 0)));
    }
}
