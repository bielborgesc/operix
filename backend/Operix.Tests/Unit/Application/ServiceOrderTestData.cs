using Operix.Application.Common;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Tests.Unit.Application;

internal static class ServiceOrderTestData
{
    public static CompanyRequester Requester(Guid companyId, CompanyRole role = CompanyRole.Owner, Guid? userId = null) =>
        new(companyId, userId ?? Guid.NewGuid(), role);

    public static ServiceOrder Order(Guid companyId, ServiceOrderStatus status = ServiceOrderStatus.InProgress, decimal total = 100m, Guid? assignedToId = null)
    {
        var order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Number = "OS-0001",
            ClientId = Guid.NewGuid(),
            Client = new Client { Name = "Maria" },
            AssignedToId = assignedToId,
            Description = "Troca de tela",
            Status = status
        };
        order.ReplaceItems([ServiceOrderService.Create("Serviço", total)], []);
        return order;
    }
}
