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
        Guid companyId, Guid saleId, CancellationToken ct = default)
    {
        var sale = await saleRepo.GetByIdAsync(saleId, companyId, ct)
            ?? throw new NotFoundException("Venda não encontrada.");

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

        var saleResponse = new SaleResponse
        {
            Id = sale.Id,
            CompanyId = sale.CompanyId,
            Number = sale.Number,
            ClientId = sale.ClientId,
            ClientName = sale.Client?.Name,
            CashRegisterSessionId = sale.CashRegisterSessionId,
            SoldByUserId = sale.SoldByUserId,
            GrossAmount = sale.GrossAmount,
            DiscountAmount = sale.DiscountAmount,
            TotalAmount = sale.TotalAmount,
            Status = sale.Status.ToString(),
            ClosedAt = sale.ClosedAt,
            CreatedAt = sale.CreatedAt,
            Items = sale.Items.Select(i => new SaleItemResponse
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductName,
                VariantDescription = i.VariantDescription,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Subtotal = i.Subtotal
            }).ToList(),
            Payments = sale.Payments.Select(p => new SalePaymentResponse
            {
                Id = p.Id,
                Method = p.Method.ToString(),
                Amount = p.Amount
            }).ToList()
        };

        return new SalePdfData(
            Sale: saleResponse,
            CompanyName: company.Name,
            CompanyPhone: string.IsNullOrWhiteSpace(company.Phone) ? null : company.Phone,
            CompanyAddress: companyAddress,
            SoldByUserName: soldByName
        );
    }
}
