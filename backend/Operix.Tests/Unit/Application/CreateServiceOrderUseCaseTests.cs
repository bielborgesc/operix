using Moq;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateServiceOrderUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo = null!;
    private Mock<IClientRepository> _clientRepo = null!;
    private Mock<ICompanyRepository> _companyRepo = null!;
    private Mock<ICompanyMemberRepository> _memberRepo = null!;
    private CreateServiceOrderUseCase _sut = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();
    private ServiceOrder? _added;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _clientRepo = new Mock<IClientRepository>();
        _companyRepo = new Mock<ICompanyRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _added = null;

        _clientRepo.Setup(r => r.GetByIdAsync(_clientId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Client { Id = _clientId, CompanyId = _companyId, Name = "Maria" });
        _companyRepo.Setup(r => r.NextServiceOrderNumberAsync(_companyId, It.IsAny<CancellationToken>())).ReturnsAsync(7);
        _repo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, CancellationToken>((o, _) => _added = o);

        _sut = new CreateServiceOrderUseCase(_repo.Object, _clientRepo.Object, _companyRepo.Object, _memberRepo.Object, new ImmediateUnitOfWork());
    }

    private CreateServiceOrderRequest Request(Guid? assignedToId = null) => new(
        _clientId, assignedToId, "Troca de tela", null, null,
        [new ServiceItemRequest("Mão de obra", 80m)],
        [new ServicePartRequest("Tela", 120.50m)]);

    [Test]
    public async Task Create_UsesReservedNumberAndSumsItems()
    {
        var result = await _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request());

        Assert.That(_added!.Number, Is.EqualTo("OS-0007"));
        Assert.That(result.TotalValue, Is.EqualTo(200.50m));
        Assert.That(_added.StatusHistory, Has.Count.EqualTo(1));
    }

    [Test]
    public void Create_ClientFromAnotherCompany_ThrowsNotFound()
    {
        var other = ServiceOrderTestData.Requester(Guid.NewGuid());

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(other, Request()));
    }

    [Test]
    public void Create_AssigneeNotActiveMember_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request(Guid.NewGuid())));
        Assert.That(_added, Is.Null);
    }

    [Test]
    public async Task Create_AssigneeActiveMember_IsAssigned()
    {
        var memberId = Guid.NewGuid();
        _memberRepo.Setup(r => r.IsActiveMemberAsync(memberId, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), Request(memberId));

        Assert.That(_added!.AssignedToId, Is.EqualTo(memberId));
    }

    [Test]
    public async Task Create_ByTechnician_IsAlwaysAssignedToThemselves()
    {
        var technician = ServiceOrderTestData.Requester(_companyId, CompanyRole.Technician);
        _clientRepo.Setup(r => r.IsClientOfAssigneeAsync(_clientId, _companyId, technician.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _sut.ExecuteAsync(technician, Request(Guid.NewGuid()));

        Assert.That(_added!.AssignedToId, Is.EqualTo(technician.UserId));
    }

    [Test]
    public void Create_NegativePrice_Throws()
    {
        var request = Request() with { Services = [new ServiceItemRequest("Serviço", -1m)] };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), request));
    }

    [Test]
    public void Create_BlankDescription_Throws()
    {
        var request = Request() with { Description = " " };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), request));
    }
}
