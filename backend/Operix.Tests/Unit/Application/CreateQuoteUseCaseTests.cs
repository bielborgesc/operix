using Moq;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Quotes;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateQuoteUseCaseTests
{
    private Mock<IQuoteRepository> _repo = null!;
    private Mock<IClientRepository> _clientRepo = null!;
    private Mock<ICompanyRepository> _companyRepo = null!;
    private Mock<ICompanySettingsRepository> _settingsRepo = null!;
    private CreateQuoteUseCase _sut = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();
    private Quote? _added;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IQuoteRepository>();
        _clientRepo = new Mock<IClientRepository>();
        _companyRepo = new Mock<ICompanyRepository>();
        _settingsRepo = new Mock<ICompanySettingsRepository>();
        _added = null;

        _clientRepo.Setup(r => r.GetByIdAsync(_clientId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Client { Id = _clientId, CompanyId = _companyId, Name = "Empresa XYZ" });
        _companyRepo.Setup(r => r.NextQuoteNumberAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(3);
        _repo.Setup(r => r.AddAsync(It.IsAny<Quote>(), It.IsAny<CancellationToken>()))
            .Callback<Quote, CancellationToken>((q, _) => _added = q);
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                _added!.Responsible = new User { Name = "Responsável" };
                return _added;
            });

        _sut = new CreateQuoteUseCase(_repo.Object, _clientRepo.Object, _companyRepo.Object, _settingsRepo.Object, new ImmediateUnitOfWork());
    }

    private CreateQuoteRequest Request(decimal discount = 0, DiscountType type = DiscountType.Fixed, DateTime? validUntil = null) => new(
        _clientId, "Manutenção preventiva", null, null, discount, type, validUntil,
        [new QuoteItemRequest(QuoteItemType.Service, "Revisão", 2, 150m)]);

    [Test]
    public async Task Create_ReturnsTotalsNumberAndResponsibleName()
    {
        var result = await _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request(10.5m, DiscountType.Percentage));

        Assert.That(result.Number, Is.EqualTo("ORC-0003"));
        Assert.That(result.Subtotal, Is.EqualTo(300m));
        Assert.That(result.Total, Is.EqualTo(268.50m));
        Assert.That(result.ResponsibleName, Is.EqualTo("Responsável"));
    }

    [Test]
    public async Task Create_WithoutValidity_UsesCompanyDefaultAndDefaultNotes()
    {
        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteDefaultValidityDays = 15, QuoteDefaultClientNotes = "Garantia de 90 dias" });

        await _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request());

        Assert.That(_added!.ValidUntil, Is.EqualTo(DateTime.UtcNow.Date.AddDays(15)));
        Assert.That(_added.ClientNotes, Is.EqualTo("Garantia de 90 dias"));
    }

    [Test]
    public void Create_DiscountAboveSubtotal_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request(301m)));
        Assert.That(_added, Is.Null);
    }

    [Test]
    public void Create_PastValidity_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request(validUntil: DateTime.UtcNow.Date.AddDays(-1))));
    }

    [Test]
    public void Create_WithoutItems_Throws()
    {
        var request = Request() with { Items = [] };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), request));
    }

    [Test]
    public void Create_ThirteenInstallments_Throws()
    {
        var request = Request() with { PaymentType = PaymentType.Installment, InstallmentCount = 13 };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), request));
    }

    [Test]
    public void Create_ClientFromAnotherCompany_ThrowsNotFound()
    {
        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(Guid.NewGuid()), Request()));
    }
}
