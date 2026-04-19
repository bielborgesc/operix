using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.ValueObjects;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class GetClientsUseCaseTests
{
    private Mock<IClientRepository> _clientRepo;
    private GetClientsUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();

    [SetUp]
    public void SetUp()
    {
        _clientRepo = new Mock<IClientRepository>();
        _sut = new GetClientsUseCase(_clientRepo.Object);
    }

    private Client MakeClient(string name) => new()
    {
        Id = Guid.NewGuid(),
        CompanyId = _companyId,
        Name = name,
        Type = ClientType.Individual,
        Phone = "11999999999",
        Address = new Address(),
        CreatedAt = DateTime.UtcNow
    };

    [Test]
    public async Task GetClients_ReturnsPagedResult()
    {
        var clients = new List<Client> { MakeClient("Alice"), MakeClient("Bob") };
        _clientRepo.Setup(r => r.GetPagedAsync(_companyId, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((clients, 2));

        var result = await _sut.ExecuteAsync(_companyId, null, 1, 20, CancellationToken.None);

        Assert.That(result.Items.Count, Is.EqualTo(2));
        Assert.That(result.TotalCount, Is.EqualTo(2));
        Assert.That(result.Page, Is.EqualTo(1));
        Assert.That(result.TotalPages, Is.EqualTo(1));
    }

    [Test]
    public async Task GetClients_EmptyResult_ReturnsEmptyPage()
    {
        _clientRepo.Setup(r => r.GetPagedAsync(_companyId, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Client>(), 0));

        var result = await _sut.ExecuteAsync(_companyId, null, 1, 20, CancellationToken.None);

        Assert.That(result.Items, Is.Empty);
        Assert.That(result.TotalCount, Is.EqualTo(0));
        Assert.That(result.TotalPages, Is.EqualTo(0));
    }

    [Test]
    public async Task GetClients_InvalidPage_DefaultsToOne()
    {
        _clientRepo.Setup(r => r.GetPagedAsync(_companyId, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Client>(), 0));

        var result = await _sut.ExecuteAsync(_companyId, null, -5, 20, CancellationToken.None);

        Assert.That(result.Page, Is.EqualTo(1));
    }

    [Test]
    public async Task GetClients_ExcessivePageSize_CapsAt100()
    {
        _clientRepo.Setup(r => r.GetPagedAsync(_companyId, null, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Client>(), 0));

        await _sut.ExecuteAsync(_companyId, null, 1, 500, CancellationToken.None);

        _clientRepo.Verify(r => r.GetPagedAsync(_companyId, null, 1, 100, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetClients_CalculatesTotalPagesCorrectly()
    {
        var clients = Enumerable.Range(1, 20).Select(i => MakeClient($"Cliente {i}")).ToList();
        _clientRepo.Setup(r => r.GetPagedAsync(_companyId, null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((clients, 45));

        var result = await _sut.ExecuteAsync(_companyId, null, 1, 20, CancellationToken.None);

        Assert.That(result.TotalPages, Is.EqualTo(3));
    }
}
