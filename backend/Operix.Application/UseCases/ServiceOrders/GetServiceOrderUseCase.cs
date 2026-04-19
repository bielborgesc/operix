using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class GetServiceOrderUseCase(IServiceOrderRepository repo)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(Guid companyId, Guid id, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Ordem de serviço não encontrada.");

        return GetServiceOrdersUseCase.ToResponse(order);
    }
}
