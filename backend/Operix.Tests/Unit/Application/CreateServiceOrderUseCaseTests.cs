using Moq;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateServiceOrderUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo;
    private Mock<IClientRepository> _clientRepo;
    private Mock<IUserRepository> _userRepo;
    private CreateServiceOrderUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();
    private Client _client = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _clientRepo = new Mock<IClientRepository>();
        _userRepo = new Mock<IUserRepository>();
        _sut = new CreateServiceOrderUseCase(_repo.Object, _clientRepo.Object, _userRepo.Object);

        _client = new Client { Id = _clientId, CompanyId = _companyId, Name = "João", Phone = "11999999999" };
        _clientRepo.Setup(r => r.GetByIdAsync(_clientId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_client);
        _repo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _repo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private CreateServiceOrderRequest ValidRequest() =>
        new(_clientId, null, "Trocar tela quebrada", null, null, [], []);

    [Test]
    public async Task CreateOrder_ValidRequest_ReturnsResponse()
    {
        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Number, Is.EqualTo("OS-0001"));
        Assert.That(result.Status, Is.EqualTo(ServiceOrderStatus.Open));
        Assert.That(result.ClientId, Is.EqualTo(_clientId));
        _repo.Verify(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateOrder_SequentialNumber_UsesCount()
    {
        _repo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(41);

        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(result.Number, Is.EqualTo("OS-0042"));
    }

    [Test]
    public void CreateOrder_EmptyDescription_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Description = "" };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));
    }

    [Test]
    public void CreateOrder_ClientNotFound_ThrowsNotFoundException()
    {
        _clientRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None));
    }

    [Test]
    public async Task CreateOrder_WithServicesAndParts_CalculatesTotalValue()
    {
        var request = new CreateServiceOrderRequest(
            _clientId, null, "Manutenção", null, null,
            [new ServiceItemRequest("Mão de obra", 150m)],
            [new ServicePartRequest("Peça X", 80m)]);

        var result = await _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None);

        Assert.That(result.TotalValue, Is.EqualTo(230m));
        Assert.That(result.Services.Count, Is.EqualTo(1));
        Assert.That(result.Parts.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task CreateOrder_CreatesInitialStatusHistoryEntry()
    {
        var result = await _sut.ExecuteAsync(_companyId, _userId, ValidRequest(), CancellationToken.None);

        Assert.That(result.StatusHistory.Count, Is.EqualTo(1));
        Assert.That(result.StatusHistory[0].Status, Is.EqualTo(ServiceOrderStatus.Open));
    }

    [Test]
    public void CreateOrder_AssignedUserNotFound_ThrowsNotFoundException()
    {
        var assignedId = Guid.NewGuid();
        _userRepo.Setup(r => r.GetByIdAsync(assignedId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var request = ValidRequest() with { AssignedToId = assignedId };
        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, _userId, request, CancellationToken.None));
    }
}
