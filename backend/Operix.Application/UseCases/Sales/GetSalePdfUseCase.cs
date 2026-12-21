using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class GetSalePdfUseCase(
    ISaleRepository saleRepo,
    ICompanyRepository companyRepo,
    IUserRepository userRepo)
{
    public async Task<SalePdfData> ExecuteAsync(
        CompanyRequester requester, Guid saleId, CancellationToken ct = default)
    {
        var companyId = requester.CompanyId;
        var sale = await SaleAccess.GetVisibleAsync(saleRepo, requester, saleId, ct);

        var company = await companyRepo.GetByIdAsync(companyId, ct)
            ?? throw new NotFoundException("Empresa não encontrada.");

        var user = await userRepo.GetByIdAsync(sale.SoldByUserId, ct);
        var soldByName = user?.Name ?? "—";

        // Build a simple one-line address for the receipt header
        string? companyAddress = null;
        var addr = company.Address;
        if (addr != null)
        {
            var parts = new[] { addr.Street, addr.Number, addr.Neighborhood, addr.City, addr.State }
                .Where(s => !string.IsNullOrWhiteSpace(s));
            var joined = string.Join(", ", parts);
            if (!string.IsNullOrWhiteSpace(joined))
                companyAddress = joined;
        }

        var saleResponse = SaleMapper.ToResponse(sale);

        return new SalePdfData(
            Sale: saleResponse,
            CompanyName: company.Name,
            CompanyPhone: string.IsNullOrWhiteSpace(company.Phone) ? null : company.Phone,
            CompanyAddress: companyAddress,
            SoldByUserName: soldByName,
            SoldAtLocal: BrazilTime.FromUtc(sale.ClosedAt ?? sale.CreatedAt)
        );
    }
}
