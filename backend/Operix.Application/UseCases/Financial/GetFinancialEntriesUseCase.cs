using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Financial;

public class GetFinancialEntriesUseCase(IFinancialEntryRepository repo)
{
    public async Task<PagedResponse<FinancialEntryResponse>> ExecuteAsync(
        Guid companyId, FinancialEntryType? type, FinancialEntryStatus? status, Guid? clientId,
        DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var (items, total) = await repo.GetPagedAsync(companyId, type, status, clientId, startDate, endDate, page, pageSize, ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponse<FinancialEntryResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, totalPages);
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
