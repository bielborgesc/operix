using Operix.Application.Common;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

internal static class SaleAccess
{
    /// <summary>
    /// The sale, when it belongs to the company and the requester may see it. A technician only
    /// sees the sales they made (the sale shows a client name, and technicians only see clients
    /// of their own orders); any other sale answers as not found.
    /// </summary>
    public static async Task<Sale> GetVisibleAsync(
        ISaleRepository saleRepo, CompanyRequester requester, Guid saleId, CancellationToken ct)
    {
        var sale = await saleRepo.GetByIdAsync(saleId, requester.CompanyId, ct);
        if (sale is null || (requester.IsTechnician && sale.SoldByUserId != requester.UserId))
            throw new NotFoundException("Venda não encontrada.");
        return sale;
    }
}
