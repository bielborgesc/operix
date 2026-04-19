using Moq;
using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class UpdateClientUseCaseTests
{
    private Mock<IClientRepository> _clientRepo;
    private UpdateClientUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private Client _client = null!;

    [SetUp]
    public void SetUp()
    {
        _clientRepo = new Mock<IClientRepository>();
        _sut = new UpdateClientUseCase(_clientRepo.Object);

        _client = new Client
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Antigo Nome",
            Type = ClientType.Individual,
            Phone = "11999999999",
            Address = new Address(),
            CreatedAt = DateTime.UtcNow
        };

        _clientRepo.Setup(r => r.GetByIdAsync(_client.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_client);
        _clientRepo.Setup(r => r.UpdateAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private UpdateClientRequest ValidRequest() =>
        new("Novo Nome", ClientType.Individual, null, "11988888888", null,
            null, null, null, null, null, null, null, null);

    [Test]
    public async Task UpdateClient_ValidRequest_UpdatesAndReturns()
    {
        var result = await _sut.ExecuteAsync(_companyId, _client.Id, ValidRequest(), CancellationToken.None);

        Assert.That(result.Name, Is.EqualTo("Novo Nome"));
        Assert.That(result.Phone, Is.EqualTo("11988888888"));
        _clientRepo.Verify(r => r.UpdateAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void UpdateClient_NotFound_ThrowsNotFoundException()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(), ValidRequest(), CancellationToken.None));
    }

    [Test]
    public void UpdateClient_EmptyName_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Name = "  " };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _client.Id, request, CancellationToken.None));
    }

    [Test]
    public void UpdateClient_InvalidCpf_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Document = "000.000.000-00" };

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _client.Id, request, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("CPF"));
    }

    [Test]
    public async Task UpdateClient_ValidCpf_Succeeds()
    {
        var request = ValidRequest() with { Document = "529.982.247-25" };

        var result = await _sut.ExecuteAsync(_companyId, _client.Id, request, CancellationToken.None);

        Assert.That(result.Document, Is.EqualTo("529.982.247-25"));
    }

    [Test]
    public async Task UpdateClient_UpdatesAddress()
    {
        var request = ValidRequest() with { ZipCode = "01001000", City = "São Paulo", State = "SP" };

        var result = await _sut.ExecuteAsync(_companyId, _client.Id, request, CancellationToken.None);

        Assert.That(result.Address!.ZipCode, Is.EqualTo("01001000"));
        Assert.That(result.Address!.City, Is.EqualTo("São Paulo"));
    }
}
