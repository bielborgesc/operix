using Moq;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ChangeServiceOrderStatusUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo;
    private Mock<ICompanyMemberRepository> _memberRepo;
    private Mock<IFinancialEntryRepository> _financialRepo;
    private ChangeServiceOrderStatusUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private ServiceOrder _order = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _financialRepo = new Mock<IFinancialEntryRepository>();
        _sut = new ChangeServiceOrderStatusUseCase(_repo.Object, _memberRepo.Object, _financialRepo.Object);

        _order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "OS-0001",
            ClientId = Guid.NewGuid(),
            Description = "Teste",
            Status = ServiceOrderStatus.Open,
            TotalValue = 100m,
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
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { Role = CompanyRole.Owner, Status = MemberStatus.Active });
        _financialRepo.Setup(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task ChangeStatus_ValidTransition_UpdatesStatus()
    {
        var result = await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ServiceOrderStatus.InProgress));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ChangeStatus_Completed_SetsClosedAt()
    {
        var result = await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        Assert.That(result.ClosedAt, Is.Not.Null);
    }

    [Test]
    public async Task ChangeStatus_Completed_WithValue_CreatesFinancialEntry()
    {
        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        _financialRepo.Verify(r => r.AddAsync(
            It.Is<FinancialEntry>(e => e.Type == FinancialEntryType.Receivable && e.Amount == 100m),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ChangeStatus_Completed_ZeroValue_DoesNotCreateFinancialEntry()
    {
        _order.TotalValue = 0;

        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Completed), CancellationToken.None);

        _financialRepo.Verify(r => r.AddAsync(It.IsAny<FinancialEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_CancelledOrder_ThrowsBusinessException()
    {
        _order.Status = ServiceOrderStatus.Cancelled;

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(
            _companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.Open), CancellationToken.None));
        Assert.That(ex!.Message, Does.Contain("cancelada"));
    }

    [Test]
    public void ChangeStatus_TechnicianOnOtherOrder_ThrowsForbiddenException()
    {
        var techId = Guid.NewGuid();
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(techId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { Role = CompanyRole.Technician, Status = MemberStatus.Active });

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(
            _companyId, _order.Id, techId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None));
    }

    [Test]
    public async Task ChangeStatus_TechnicianOnOwnOrder_Succeeds()
    {
        _order.AssignedToId = _userId;
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { Role = CompanyRole.Technician, Status = MemberStatus.Active });

        var result = await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ServiceOrderStatus.InProgress));
    }

    [Test]
    public async Task ChangeStatus_AddsHistoryEntry()
    {
        await _sut.ExecuteAsync(_companyId, _order.Id, _userId,
            new ChangeStatusRequest(ServiceOrderStatus.WaitingParts), CancellationToken.None);

        Assert.That(_order.StatusHistory.Count, Is.EqualTo(1));
        Assert.That(_order.StatusHistory.First().Status, Is.EqualTo(ServiceOrderStatus.WaitingParts));
    }

    [Test]
    public void ChangeStatus_NotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiceOrder?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(
            _companyId, Guid.NewGuid(), _userId,
            new ChangeStatusRequest(ServiceOrderStatus.InProgress), CancellationToken.None));
    }
}
