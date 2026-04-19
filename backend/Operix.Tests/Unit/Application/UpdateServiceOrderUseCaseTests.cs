using Moq;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class UpdateServiceOrderUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo;
    private Mock<IUserRepository> _userRepo;
    private UpdateServiceOrderUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private ServiceOrder _order = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _userRepo = new Mock<IUserRepository>();
        _sut = new UpdateServiceOrderUseCase(_repo.Object, _userRepo.Object);

        _order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "OS-0001",
            ClientId = Guid.NewGuid(),
            Description = "Original",
            Status = ServiceOrderStatus.Open,
            Services = [],
            Parts = [],
            StatusHistory = [],
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repo.Setup(r => r.GetByIdAsync(_order.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_order);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private UpdateServiceOrderRequest ValidRequest() =>
        new(null, "Nova descrição", null, null, [], []);

    [Test]
    public async Task UpdateOrder_ValidRequest_UpdatesDescription()
    {
        var result = await _sut.ExecuteAsync(_companyId, _order.Id, ValidRequest(), CancellationToken.None);

        Assert.That(result.Description, Is.EqualTo("Nova descrição"));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void UpdateOrder_CompletedStatus_ThrowsBusinessException()
    {
        _order.Status = ServiceOrderStatus.Completed;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _order.Id, ValidRequest(), CancellationToken.None));
    }

    [Test]
    public void UpdateOrder_CancelledStatus_ThrowsBusinessException()
    {
        _order.Status = ServiceOrderStatus.Cancelled;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _order.Id, ValidRequest(), CancellationToken.None));
    }

    [Test]
    public void UpdateOrder_EmptyDescription_ThrowsBusinessException()
    {
        var request = ValidRequest() with { Description = "" };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _order.Id, request, CancellationToken.None));
    }

    [Test]
    public void UpdateOrder_NotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiceOrder?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(), ValidRequest(), CancellationToken.None));
    }

    [Test]
    public async Task UpdateOrder_RecalculatesTotalValue()
    {
        var request = new UpdateServiceOrderRequest(null, "Teste", null, null,
            [new ServiceItemRequest("Serviço", 200m)],
            [new ServicePartRequest("Peça", 50m)]);

        var result = await _sut.ExecuteAsync(_companyId, _order.Id, request, CancellationToken.None);

        Assert.That(result.TotalValue, Is.EqualTo(250m));
    }
}
