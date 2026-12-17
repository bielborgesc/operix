using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.ServiceOrders;

public class GetServiceOrdersUseCase(IServiceOrderRepository repo)
{
    public async Task<PagedResponse<ServiceOrderResponse>> ExecuteAsync(
        CompanyRequester requester, string? search, ServiceOrderStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var filter = new ServiceOrderFilter(
            requester.CompanyId, search, status, clientId, startDate, endDate,
            AssignedToId: requester.IsTechnician ? requester.UserId : null);

        var (items, total) = await repo.GetPagedAsync(filter, page, pageSize, ct);

        return new PagedResponse<ServiceOrderResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, Paging.TotalPages(total, pageSize));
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
        o.CreatedAt, o.UpdatedAt, o.DiscountAmount);
}
