using Moq;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Quotes;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateQuoteUseCaseTests
{
    private Mock<IQuoteRepository> _repo;
    private Mock<IClientRepository> _clientRepo;
    private Mock<ICompanySettingsRepository> _settingsRepo;
    private CreateQuoteUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();
    private Client _client = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IQuoteRepository>();
        _clientRepo = new Mock<IClientRepository>();
        _settingsRepo = new Mock<ICompanySettingsRepository>();
        _sut = new CreateQuoteUseCase(_repo.Object, _clientRepo.Object, _settingsRepo.Object);

        _client = new Client { Id = _clientId, CompanyId = _companyId, Name = "Empresa XYZ", Phone = "11999999999" };
        _clientRepo.Setup(r => r.GetByIdAsync(_clientId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_client);
        _repo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repo.Setup(r => r.AddAsync(It.IsAny<Quote>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanySettings?)null);
    }

    private CreateQuoteRequest ValidRequest() =>
        new(_clientId, "Manutenção preventiva", null, null, 0, DiscountType.Fixed, null, []);

    [Test]
    public async Task CreateQuote_ValidRequest_ReturnsResponse()
    {
        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Number, Is.EqualTo("ORC-0001"));
        Assert.That(result.Status, Is.EqualTo(QuoteStatus.Draft));
    }

    [Test]
    public async Task CreateQuote_SequentialNumber()
    {
        _repo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);

        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Number, Is.EqualTo("ORC-0010"));
    }

    [Test]
    public async Task CreateQuote_UsesSettingsValidityDays()
    {
        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteDefaultValidityDays = 30 });

        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(result.ValidUntil.Date, Is.EqualTo(DateTime.UtcNow.Date.AddDays(30)));
    }

    [Test]
    public void CreateQuote_EmptyDescription_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Description = "" };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));
    }

    [Test]
    public void CreateQuote_ClientNotFound_ThrowsNotFoundException()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None));
    }

    [Test]
    public void CreateQuote_DiscountExceedsSubtotal_ThrowsBusinessException()
    {
        var request = new CreateQuoteRequest(_clientId, "Teste", null, null,
            500m, DiscountType.Fixed, null,
            [new QuoteItemRequest(QuoteItemType.Service, "Serviço", 1, 100m)]);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("Desconto"));
    }

    [Test]
    public async Task CreateQuote_WithItems_CalculatesSubtotal()
    {
        var request = new CreateQuoteRequest(_clientId, "Teste", null, null, 0, DiscountType.Fixed, null,
            [
                new QuoteItemRequest(QuoteItemType.Service, "Mão de obra", 2, 100m),
                new QuoteItemRequest(QuoteItemType.Part, "Peça", 3, 50m)
            ]);

        var result = await _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None);

        Assert.That(result.Subtotal, Is.EqualTo(350m));
        Assert.That(result.Total, Is.EqualTo(350m));
    }

    [Test]
    public async Task CreateQuote_WithPercentageDiscount_CalculatesTotal()
    {
        var request = new CreateQuoteRequest(_clientId, "Teste", null, null,
            10m, DiscountType.Percentage, null,
            [new QuoteItemRequest(QuoteItemType.Service, "Serviço", 1, 200m)]);

        var result = await _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None);

        Assert.That(result.Total, Is.EqualTo(180m));
    }
}
