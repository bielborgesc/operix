using Operix.Application.Common;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class DeleteServiceOrderUseCase(IServiceOrderRepository repo)
{
    public async Task ExecuteAsync(CompanyRequester requester, Guid id, CancellationToken ct = default)
    {
        var order = await ServiceOrderAssignee.GetVisibleOrderAsync(requester, id, repo, ct);

        if (order.Status == ServiceOrderStatus.Completed)
            throw new BusinessException("Não é possível excluir uma OS concluída.");

        await repo.DeleteAsync(order, ct);
    }
}
