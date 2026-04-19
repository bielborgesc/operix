using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class DeleteServiceOrderUseCase(IServiceOrderRepository repo)
{
    public async Task ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Ordem de serviço não encontrada.");

        if (order.Status == ServiceOrderStatus.Completed)
            throw new BusinessException("Não é possível excluir uma OS concluída.");

        await repo.DeleteAsync(order, ct);
    }
}
