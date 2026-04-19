using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class CreateServiceOrderUseCase(
    IServiceOrderRepository repo,
    IClientRepository clientRepo,
    IUserRepository userRepo)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        Guid companyId, Guid requestingUserId, CreateServiceOrderRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        var client = await clientRepo.GetByIdAsync(request.ClientId, companyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        if (request.AssignedToId.HasValue)
        {
            var assignedUser = await userRepo.GetByIdAsync(request.AssignedToId.Value, ct)
                ?? throw new NotFoundException("Usuário responsável não encontrado.");
        }

        var count = await repo.CountByCompanyAsync(companyId, ct);
        var number = $"OS-{(count + 1):D4}";

        var order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Number = number,
            ClientId = request.ClientId,
            AssignedToId = request.AssignedToId,
            Description = request.Description.Trim(),
            InternalNotes = request.InternalNotes?.Trim(),
            ExpectedDate = request.ExpectedDate,
            Status = ServiceOrderStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (request.Services?.Count > 0)
        {
            order.Services = request.Services.Select(s => new ServiceOrderService
            {
                Id = Guid.NewGuid(),
                ServiceOrderId = order.Id,
                Name = s.Name,
                Price = s.Price
            }).ToList();
        }

        if (request.Parts?.Count > 0)
        {
            order.Parts = request.Parts.Select(p => new ServiceOrderPart
            {
                Id = Guid.NewGuid(),
                ServiceOrderId = order.Id,
                Description = p.Description,
                Value = p.Value
            }).ToList();
        }

        order.TotalValue = order.Services.Sum(s => s.Price) + order.Parts.Sum(p => p.Value);

        order.StatusHistory = [new ServiceOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            ServiceOrderId = order.Id,
            Status = ServiceOrderStatus.Open,
            ChangedById = requestingUserId,
            ChangedAt = DateTime.UtcNow
        }];

        await repo.AddAsync(order, ct);

        order.Client = client;
        return GetServiceOrdersUseCase.ToResponse(order);
    }
}
