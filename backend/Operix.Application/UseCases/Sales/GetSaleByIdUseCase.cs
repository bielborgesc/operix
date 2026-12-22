using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Sales;

public class GetSaleByIdUseCase(ISaleRepository saleRepo)
{
    public async Task<SaleResponse> ExecuteAsync(CompanyRequester requester, Guid saleId, CancellationToken ct = default) =>
        SaleMapper.ToResponse(await SaleAccess.GetVisibleAsync(saleRepo, requester, saleId, ct));
}
