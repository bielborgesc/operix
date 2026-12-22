using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class UpdateServiceOrderUseCase(
    IServiceOrderRepository repo,
    ICompanyMemberRepository memberRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        CompanyRequester requester, Guid id, UpdateServiceOrderRequest request, CancellationToken ct = default)
    {
        var order = await ServiceOrderAssignee.GetVisibleOrderAsync(requester, id, repo, ct);
        order.EnsureEditable();

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        order.AssignedToId = await ServiceOrderAssignee.ResolveAsync(requester, request.AssignedToId, memberRepo, ct);
        order.Description = request.Description.Trim();
        order.InternalNotes = request.InternalNotes?.Trim();
        order.ExpectedDate = request.ExpectedDate;
        order.UpdatedAt = DateTime.UtcNow;
        order.ReplaceItems(
            (request.Services ?? []).Select(s => ServiceOrderService.Create(s.Name, s.Price)),
            (request.Parts ?? []).Select(p => ServiceOrderPart.Create(p.Description, p.Value)));

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await repo.UpdateAsync(order, ct);
            return true;
        }, ct);

        var saved = await repo.GetByIdAsync(order.Id, requester.CompanyId, ct) ?? order;
        return GetServiceOrdersUseCase.ToResponse(saved);
    }
}
