using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.ServiceOrders;

public class GetServiceOrdersUseCase(IServiceOrderRepository repo)
{
    public async Task<PagedResponse<ServiceOrderResponse>> ExecuteAsync(
        Guid companyId, string? search, ServiceOrderStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var (items, total) = await repo.GetPagedAsync(companyId, search, status, clientId, startDate, endDate, page, pageSize, ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponse<ServiceOrderResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, totalPages);
    }

    internal static ServiceOrderResponse ToResponse(Domain.Entities.ServiceOrder o) => new(
        o.Id, o.Number, o.ClientId,
        o.Client?.Name ?? string.Empty,
        o.AssignedToId, o.AssignedTo?.Name,
        o.Description, o.InternalNotes, o.ExpectedDate, o.ClosedAt, o.TotalValue, o.Status,
        o.Services.Select(s => new ServiceItemDto(s.Id, s.Name, s.Price)).ToList(),
        o.Parts.Select(p => new ServicePartDto(p.Id, p.Description, p.Value)).ToList(),
        o.StatusHistory.OrderBy(h => h.ChangedAt)
            .Select(h => new StatusHistoryDto(h.Status, h.ChangedBy?.Name ?? string.Empty, h.ChangedAt))
            .ToList(),
        o.CreatedAt, o.UpdatedAt);
}
