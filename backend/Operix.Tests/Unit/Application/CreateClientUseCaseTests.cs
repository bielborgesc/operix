using Moq;
using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateClientUseCaseTests
{
    private Mock<IClientRepository> _clientRepo;
    private CreateClientUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();

    [SetUp]
    public void SetUp()
    {
        _clientRepo = new Mock<IClientRepository>();
        _sut = new CreateClientUseCase(_clientRepo.Object);

        _clientRepo.Setup(r => r.AddAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private static CreateClientRequest ValidRequest(ClientType type = ClientType.Individual, string? document = null) =>
        new("João Silva", type, document, "11999999999", "joao@email.com",
            "01001000", "Praça da Sé", "1", null, "Sé", "São Paulo", "SP", null);

    [Test]
    public async Task CreateClient_ValidIndividualRequest_ReturnsResponse()
    {
        var result = await _sut.ExecuteAsync(_companyId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Name, Is.EqualTo("João Silva"));
        Assert.That(result.Type, Is.EqualTo(ClientType.Individual));
        _clientRepo.Verify(r => r.AddAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateClient_WithValidCpf_Succeeds()
    {
        var result = await _sut.ExecuteAsync(_companyId, ValidRequest(ClientType.Individual, "529.982.247-25"), CancellationToken.None);

        Assert.That(result.Document, Is.EqualTo("529.982.247-25"));
    }

    [Test]
    public async Task CreateClient_WithValidCnpj_Succeeds()
    {
        var result = await _sut.ExecuteAsync(_companyId, ValidRequest(ClientType.Company, "11.222.333/0001-81"), CancellationToken.None);

        Assert.That(result.Document, Is.EqualTo("11.222.333/0001-81"));
    }

    [Test]
    public void CreateClient_EmptyName_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Name = "" };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
    }

    [Test]
    public async Task CreateClient_EmptyPhone_StoresNull()
    {
        Client? saved = null;
        _clientRepo.Setup(r => r.AddAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()))
            .Callback<Client, CancellationToken>((c, _) => saved = c);

        await _sut.ExecuteAsync(_companyId, ValidRequest() with { Phone = "  " }, CancellationToken.None);

        Assert.That(saved!.Phone, Is.Null);
    }

    [Test]
    public void CreateClient_InvalidCpf_ThrowsBusinessException()
    {
        var request = ValidRequest(ClientType.Individual, "111.111.111-11");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("CPF"));
    }

    [Test]
    public void CreateClient_InvalidCnpj_ThrowsBusinessException()
    {
        var request = ValidRequest(ClientType.Company, "11.111.111/1111-11");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, request, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("CNPJ"));
    }

    [Test]
    public async Task CreateClient_NullDocument_Succeeds()
    {
        var result = await _sut.ExecuteAsync(_companyId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Document, Is.Null);
    }

    [Test]
    public async Task CreateClient_TrimsWhitespace()
    {
        var request = ValidRequest() with { Name = "  João  ", Phone = " 11999999999 " };

        var result = await _sut.ExecuteAsync(_companyId, request, CancellationToken.None);

        Assert.That(result.Name, Is.EqualTo("João"));
    }
}
