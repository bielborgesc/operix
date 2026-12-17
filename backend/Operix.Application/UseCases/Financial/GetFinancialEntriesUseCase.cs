using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Financial;

public class GetFinancialEntriesUseCase(IFinancialEntryRepository repo)
{
    public async Task<PagedResponse<FinancialEntryResponse>> ExecuteAsync(
        FinancialEntryFilter filter, int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var (items, total) = await repo.GetPagedAsync(filter, page, pageSize, ct);

        return new PagedResponse<FinancialEntryResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, Paging.TotalPages(total, pageSize));
    }

    internal static FinancialEntryResponse ToResponse(Domain.Entities.FinancialEntry e) => new(
        e.Id, e.Type, e.Description,
        e.ClientId, e.Client?.Name,
        e.SupplierName,
        e.Amount, e.DueDate, e.PaidAt,
        e.Category, e.Notes, e.Status, e.Origin,
        e.ServiceOrderId, e.QuoteId,
        e.PaidAmount, e.ParentEntryId, e.InstallmentNumber, e.TotalInstallments,
        e.CreatedAt);
}
