using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class GetClientUseCaseTests
{
    private Mock<IClientRepository> _clientRepo;
    private GetClientUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private Client _client = null!;

    [SetUp]
    public void SetUp()
    {
        _clientRepo = new Mock<IClientRepository>();
        _sut = new GetClientUseCase(_clientRepo.Object);

        _client = new Client
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Maria Oliveira",
            Type = ClientType.Individual,
            Phone = "11988888888",
            Address = new Address { City = "SP" },
            CreatedAt = DateTime.UtcNow
        };
    }

    [Test]
    public async Task GetClient_ExistingClient_ReturnsResponse()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(_client.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_client);

        var result = await _sut.ExecuteAsync(_companyId, _client.Id, CancellationToken.None);

        Assert.That(result.Id, Is.EqualTo(_client.Id));
        Assert.That(result.Name, Is.EqualTo("Maria Oliveira"));
    }

    [Test]
    public void GetClient_NotFound_ThrowsNotFoundException()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(), CancellationToken.None));
    }

    [Test]
    public void GetClient_WrongCompany_ThrowsNotFoundException()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(_client.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, _client.Id, CancellationToken.None));
    }
}
