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
public class UpdateServiceOrderUseCaseTests
{
    private Mock<IServiceOrderRepository> _repo = null!;
    private Mock<ICompanyMemberRepository> _memberRepo = null!;
    private UpdateServiceOrderUseCase _sut = null!;
    private readonly Guid _companyId = Guid.NewGuid();
    private ServiceOrder _order = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IServiceOrderRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _order = ServiceOrderTestData.Order(_companyId, ServiceOrderStatus.Open, 300m);
        _repo.Setup(r => r.GetByIdAsync(_order.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_order);
        _sut = new UpdateServiceOrderUseCase(_repo.Object, _memberRepo.Object, new ImmediateUnitOfWork());
    }

    private static UpdateServiceOrderRequest Request(decimal price) =>
        new(null, "Nova descrição", null, null, [new ServiceItemRequest("Serviço", price)], []);

    [Test]
    public async Task Update_ReplacesItemsAndKeepsQuoteDiscount()
    {
        _order.ApplyDiscount(50m);

        var result = await _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), _order.Id, Request(400m));

        Assert.That(result.TotalValue, Is.EqualTo(350m));
        Assert.That(result.DiscountAmount, Is.EqualTo(50m));
        _repo.Verify(r => r.UpdateAsync(_order, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCase(ServiceOrderStatus.Completed)]
    [TestCase(ServiceOrderStatus.Cancelled)]
    public void Update_FinishedOrder_Throws(ServiceOrderStatus status)
    {
        _order.Status = status;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), _order.Id, Request(10m)));
    }

    [Test]
    public void Update_TechnicianNotAssigned_ThrowsNotFound()
    {
        var technician = ServiceOrderTestData.Requester(_companyId, CompanyRole.Technician);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(technician, _order.Id, Request(10m)));
    }

    [Test]
    public void Update_AssigneeFromOutsideCompany_Throws()
    {
        var request = Request(10m) with { AssignedToId = Guid.NewGuid() };

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ServiceOrderTestData.Requester(_companyId), _order.Id, request));
    }
}
