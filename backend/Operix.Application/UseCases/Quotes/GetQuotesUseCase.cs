using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Quotes;

public class GetQuotesUseCase(IQuoteRepository repo)
{
    public async Task<PagedResponse<QuoteResponse>> ExecuteAsync(
        Guid companyId, string? search, QuoteStatus? status,
        int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var (items, total) = await repo.GetPagedAsync(companyId, search, status, page, pageSize, ct);

        return new PagedResponse<QuoteResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, Paging.TotalPages(total, pageSize));
    }

    internal static QuoteResponse ToResponse(Domain.Entities.Quote q) => new(
        q.Id, q.Number,
        q.ClientId, q.Client?.Name ?? string.Empty,
        q.ResponsibleId, q.Responsible?.Name ?? string.Empty,
        q.Description, q.ClientNotes, q.InternalNotes,
        q.Discount, q.DiscountType, q.ValidUntil, q.Status,
        q.Items.Select(i => new QuoteItemDto(i.Id, i.Type, i.Description, i.Quantity, i.UnitPrice, i.Subtotal)).ToList(),
        q.CalculateSubtotal(), q.CalculateTotal(),
        q.ServiceOrderId,
        q.PaymentType, q.InstallmentCount,
        q.CreatedAt, q.UpdatedAt);
}
