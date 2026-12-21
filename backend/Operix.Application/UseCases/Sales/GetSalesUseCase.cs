using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Sales;

public class GetSalesUseCase(ISaleRepository saleRepo)
{
    public async Task<PagedResponse<SaleResponse>> ExecuteAsync(
        CompanyRequester requester, int page, int pageSize, string? search,
        SaleStatus? status, Guid? sessionId, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var filter = new SaleFilter(
            requester.CompanyId,
            SoldByUserId: requester.IsTechnician ? requester.UserId : null,
            Search: search,
            Status: status,
            SessionId: sessionId);

        var (items, total) = await saleRepo.GetPagedAsync(filter, page, pageSize, ct);
        return new PagedResponse<SaleResponse>(
            items.Select(SaleMapper.ToResponse).ToList(), total, page, pageSize, Paging.TotalPages(total, pageSize));
    }
}
