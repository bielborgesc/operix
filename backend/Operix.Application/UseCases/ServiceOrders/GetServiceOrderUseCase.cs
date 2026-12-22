using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.ServiceOrders;

public class GetServiceOrderUseCase(IServiceOrderRepository repo)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(CompanyRequester requester, Guid id, CancellationToken ct = default)
    {
        var order = await ServiceOrderAssignee.GetVisibleOrderAsync(requester, id, repo, ct);
        return GetServiceOrdersUseCase.ToResponse(order);
    }
}
