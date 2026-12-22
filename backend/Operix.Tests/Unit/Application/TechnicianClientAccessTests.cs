using Moq;
using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

/// <summary>Technicians see only name and phone, and only of clients in service orders assigned to them.</summary>
[TestFixture]
public class TechnicianClientAccessTests
{
    private Mock<IClientRepository> _clientRepo = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyRequester _technician = null!;
    private Client _client = null!;

    [SetUp]
    public void SetUp()
    {
        _clientRepo = new Mock<IClientRepository>();
        _technician = ServiceOrderTestData.Requester(_companyId, CompanyRole.Technician);
        _client = new Client
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Maria",
            Phone = "11999990000",
            Document = "12345678909",
            Email = "maria@example.com",
            Type = ClientType.Individual
        };
        _clientRepo.Setup(r => r.GetByIdAsync(_client.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_client);
    }

    private void AssignClientToTechnician() =>
        _clientRepo.Setup(r => r.IsClientOfAssigneeAsync(_client.Id, _companyId, _technician.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

    [Test]
    public async Task List_ReturnsOnlyContactOfOwnClients()
    {
        _clientRepo.Setup(r => r.GetPagedForAssigneeAsync(_companyId, _technician.UserId, "ma", 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([_client], 1));

        var result = await new GetClientsUseCase(_clientRepo.Object).ExecuteForTechnicianAsync(_technician, "ma", 1, 20);

        var contact = result.Items.Single();
        Assert.That(contact, Is.EqualTo(new Operix.Application.DTOs.Clients.ClientContactResponse(_client.Id, "Maria", "11999990000")));
        Assert.That(result.TotalCount, Is.EqualTo(1));
    }

    [Test]
    public async Task GetById_ClientOfOwnOrder_ReturnsContactOnly()
    {
        AssignClientToTechnician();

        var result = await new GetClientUseCase(_clientRepo.Object).ExecuteForTechnicianAsync(_technician, _client.Id);

        Assert.That(result.Name, Is.EqualTo("Maria"));
        Assert.That(result.Phone, Is.EqualTo("11999990000"));
    }

    [Test]
    public void GetById_ClientOutsideOwnOrders_ThrowsNotFound()
    {
        Assert.ThrowsAsync<NotFoundException>(() => new GetClientUseCase(_clientRepo.Object).ExecuteForTechnicianAsync(_technician, _client.Id));
    }

    [Test]
    public void CreateOrder_ForClientOutsideOwnOrders_ThrowsNotFound()
    {
        var repo = new Mock<IServiceOrderRepository>();
        var sut = new CreateServiceOrderUseCase(repo.Object, _clientRepo.Object, new Mock<ICompanyRepository>().Object,
            new Mock<ICompanyMemberRepository>().Object, new ImmediateUnitOfWork());

        Assert.ThrowsAsync<NotFoundException>(() => sut.ExecuteAsync(_technician, OrderFor(_client.Id)));
        repo.Verify(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateOrder_ForClientOfOwnOrder_IsAllowed()
    {
        AssignClientToTechnician();
        var repo = new Mock<IServiceOrderRepository>();
        var companyRepo = new Mock<ICompanyRepository>();
        companyRepo.Setup(r => r.NextServiceOrderNumberAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var sut = new CreateServiceOrderUseCase(repo.Object, _clientRepo.Object, companyRepo.Object,
            new Mock<ICompanyMemberRepository>().Object, new ImmediateUnitOfWork());

        await sut.ExecuteAsync(_technician, OrderFor(_client.Id));

        repo.Verify(r => r.AddAsync(It.Is<ServiceOrder>(o => o.AssignedToId == _technician.UserId), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static CreateServiceOrderRequest OrderFor(Guid clientId) =>
        new(clientId, null, "Revisão", null, null, [new ServiceItemRequest("Serviço", 10m)], []);
}
