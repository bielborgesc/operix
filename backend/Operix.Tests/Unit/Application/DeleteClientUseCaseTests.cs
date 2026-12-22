using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class DeleteClientUseCaseTests
{
    private Mock<IClientRepository> _clientRepo;
    private DeleteClientUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private Client _client = null!;

    [SetUp]
    public void SetUp()
    {
        _clientRepo = new Mock<IClientRepository>();
        _sut = new DeleteClientUseCase(_clientRepo.Object);

        _client = new Client
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "José",
            Type = ClientType.Individual,
            Phone = "11999999999",
            Address = new Address(),
            CreatedAt = DateTime.UtcNow
        };

        _clientRepo.Setup(r => r.GetByIdAsync(_client.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_client);
        _clientRepo.Setup(r => r.DeleteAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task DeleteClient_NoLinkedRecords_Succeeds()
    {
        _clientRepo.Setup(r => r.HasLinkedRecordsAsync(_client.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _sut.ExecuteAsync(_companyId, _client.Id, CancellationToken.None);

        _clientRepo.Verify(r => r.DeleteAsync(_client, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void DeleteClient_HasOrdersQuotesOrEntries_ThrowsBusinessException()
    {
        _clientRepo.Setup(r => r.HasLinkedRecordsAsync(_client.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _client.Id, CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("lançamentos financeiros"));
        _clientRepo.Verify(r => r.DeleteAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void DeleteClient_NotFound_ThrowsNotFoundException()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(), CancellationToken.None));
    }

    [Test]
    public async Task DeleteClient_NotFound_NeverCallsDelete()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        try { await _sut.ExecuteAsync(_companyId, Guid.NewGuid(), CancellationToken.None); } catch { }

        _clientRepo.Verify(r => r.DeleteAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
