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
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var (items, total) = await repo.GetPagedAsync(companyId, search, status, page, pageSize, ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponse<QuoteResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, totalPages);
    }

    internal static QuoteResponse ToResponse(Domain.Entities.Quote q)
    {
        var subtotal = q.Items.Sum(i => i.Subtotal);
        var total = q.DiscountType == DiscountType.Percentage
            ? subtotal * (1 - q.Discount / 100)
            : subtotal - q.Discount;

        return new QuoteResponse(
            q.Id, q.Number,
            q.ClientId, q.Client?.Name ?? string.Empty,
            q.ResponsibleId, q.Responsible?.Name ?? string.Empty,
            q.Description, q.ClientNotes, q.InternalNotes,
            q.Discount, q.DiscountType, q.ValidUntil, q.Status,
            q.Items.Select(i => new QuoteItemDto(i.Id, i.Type, i.Description, i.Quantity, i.UnitPrice, i.Subtotal)).ToList(),
            subtotal, total,
            q.ServiceOrderId,
            q.PaymentType, q.InstallmentCount,
            q.CreatedAt, q.UpdatedAt);
    }
}
