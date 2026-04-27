using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class UpdateServiceOrderUseCase(IServiceOrderRepository repo, IUserRepository userRepo)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        Guid companyId, Guid id, UpdateServiceOrderRequest request, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Ordem de serviço não encontrada.");

        if (order.Status == ServiceOrderStatus.Completed || order.Status == ServiceOrderStatus.Cancelled)
            throw new BusinessException("Não é possível editar uma OS finalizada ou cancelada.");

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        if (request.AssignedToId.HasValue)
        {
            _ = await userRepo.GetByIdAsync(request.AssignedToId.Value, ct)
                ?? throw new NotFoundException("Usuário responsável não encontrado.");
        }

        order.AssignedToId = request.AssignedToId;
        order.Description = request.Description.Trim();
        order.InternalNotes = request.InternalNotes?.Trim();
        order.ExpectedDate = request.ExpectedDate;
        order.UpdatedAt = DateTime.UtcNow;

        order.Services = (request.Services ?? []).Select(s => new ServiceOrderService
        {
            Id = Guid.NewGuid(),
            ServiceOrderId = order.Id,
            Name = s.Name,
            Price = s.Price
        }).ToList();

        order.Parts = (request.Parts ?? []).Select(p => new ServiceOrderPart
        {
            Id = Guid.NewGuid(),
            ServiceOrderId = order.Id,
            Description = p.Description,
            Value = p.Value
        }).ToList();

        order.TotalValue = order.Services.Sum(s => s.Price) + order.Parts.Sum(p => p.Value);

        await repo.UpdateAsync(order, ct);
        return GetServiceOrdersUseCase.ToResponse(order);
    }
}
