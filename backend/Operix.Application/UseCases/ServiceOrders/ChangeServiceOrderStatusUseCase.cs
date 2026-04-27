using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class ChangeServiceOrderStatusUseCase(
    IServiceOrderRepository repo,
    ICompanyMemberRepository memberRepo,
    IFinancialEntryRepository financialRepo)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        Guid companyId, Guid id, Guid requestingUserId, ChangeStatusRequest request, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Ordem de serviço não encontrada.");

        if (order.Status == ServiceOrderStatus.Cancelled)
            throw new BusinessException("OS cancelada não pode ser reaberta.");

        var member = await memberRepo.GetByUserAndCompanyAsync(requestingUserId, companyId, ct);
        if (member?.Role == CompanyRole.Technician && order.AssignedToId != requestingUserId)
            throw new ForbiddenException("Técnico só pode alterar status de OS atribuídas a ele.");

        var previousStatus = order.Status;
        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;

        if (request.Status == ServiceOrderStatus.Completed)
            order.ClosedAt = DateTime.UtcNow;

        var history = new ServiceOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            ServiceOrderId = order.Id,
            Status = request.Status,
            ChangedById = requestingUserId,
            ChangedAt = DateTime.UtcNow
        };

        await repo.UpdateStatusAsync(order.Id, order.Status, order.UpdatedAt, order.ClosedAt, history, ct);

        if (request.Status == ServiceOrderStatus.Completed && order.TotalValue > 0)
        {
            await financialRepo.AddAsync(new FinancialEntry
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Type = FinancialEntryType.Receivable,
                Description = $"OS {order.Number} — {order.Client?.Name ?? "Cliente"}",
                ClientId = order.ClientId,
                Amount = order.TotalValue,
                DueDate = DateTime.UtcNow.Date,
                Category = "Serviços",
                Status = FinancialEntryStatus.Open,
                Origin = FinancialEntryOrigin.ServiceOrder,
                ServiceOrderId = order.Id,
                CreatedAt = DateTime.UtcNow
            }, ct);
        }

        return GetServiceOrdersUseCase.ToResponse(order);
    }
}
