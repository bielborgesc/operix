using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class CreateServiceOrderUseCase(
    IServiceOrderRepository repo,
    IClientRepository clientRepo,
    ICompanyRepository companyRepo,
    ICompanyMemberRepository memberRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        CompanyRequester requester, CreateServiceOrderRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        _ = await clientRepo.GetByIdAsync(request.ClientId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");
        // Technicians only know the clients of their own orders, so those are the only ones they can open a new order for.
        if (requester.IsTechnician &&
            !await clientRepo.IsClientOfAssigneeAsync(request.ClientId, requester.CompanyId, requester.UserId, ct))
            throw new NotFoundException("Cliente não encontrado.");

        var assigneeId = await ServiceOrderAssignee.ResolveAsync(requester, request.AssignedToId, memberRepo, ct);
        var now = DateTime.UtcNow;

        var order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = requester.CompanyId,
            ClientId = request.ClientId,
            AssignedToId = assigneeId,
            Description = request.Description.Trim(),
            InternalNotes = request.InternalNotes?.Trim(),
            ExpectedDate = request.ExpectedDate,
            Status = ServiceOrderStatus.Open,
            CreatedAt = now,
            UpdatedAt = now
        };
        order.ReplaceItems(
            (request.Services ?? []).Select(s => ServiceOrderService.Create(s.Name, s.Price)),
            (request.Parts ?? []).Select(p => ServiceOrderPart.Create(p.Description, p.Value)));
        order.RecordHistory(requester.UserId, now);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            order.Number = ServiceOrder.FormatNumber(await companyRepo.NextServiceOrderNumberAsync(requester.CompanyId, ct));
            await repo.AddAsync(order, ct);
            return order.Id;
        }, ct);

        var saved = await repo.GetByIdAsync(order.Id, requester.CompanyId, ct) ?? order;
        return GetServiceOrdersUseCase.ToResponse(saved);
    }
}
