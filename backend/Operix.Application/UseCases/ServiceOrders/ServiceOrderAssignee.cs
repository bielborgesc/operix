using Operix.Application.Common;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

internal static class ServiceOrderAssignee
{
    /// <summary>
    /// Technicians always own the orders they create or edit. Anyone else may assign the order
    /// to an active member of the same company, or leave it unassigned.
    /// </summary>
    public static async Task<Guid?> ResolveAsync(
        CompanyRequester requester, Guid? requestedAssigneeId, ICompanyMemberRepository memberRepo, CancellationToken ct)
    {
        if (requester.IsTechnician)
            return requester.UserId;

        if (requestedAssigneeId is null)
            return null;

        if (!await memberRepo.IsActiveMemberAsync(requestedAssigneeId.Value, requester.CompanyId, ct))
            throw new BusinessException("O responsável precisa ser um membro ativo da empresa.");

        return requestedAssigneeId;
    }

    /// <summary>Loads an order the requester may see. Technicians only see orders assigned to them.</summary>
    public static async Task<Domain.Entities.ServiceOrder> GetVisibleOrderAsync(
        CompanyRequester requester, Guid orderId, IServiceOrderRepository repo, CancellationToken ct)
    {
        var order = await repo.GetByIdAsync(orderId, requester.CompanyId, ct);
        if (order is null || (requester.IsTechnician && order.AssignedToId != requester.UserId))
            throw new NotFoundException("Ordem de serviço não encontrada.");
        return order;
    }
}
